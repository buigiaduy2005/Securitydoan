import * as signalR from '@microsoft/signalr';
import type { UsbRequest } from './api';

const getBaseUrl = () => {
    // Priority: VITE_API_URL from .env
    if (import.meta.env.VITE_API_URL) {
        // Remove /api suffix if present to get base host
        return import.meta.env.VITE_API_URL.replace('/api', '');
    }
    const hostname = window.location.hostname;
    const protocol = window.location.protocol;
    // Use port 5001 for HTTPS, 5000 for HTTP
    const port = protocol === 'https:' ? 5001 : 5000;
    return `${protocol}//${hostname}:${port}`;
};

const BASE_URL = getBaseUrl();
const USB_HUB_URL = `${BASE_URL}/hubs/usb`;
const CHAT_HUB_URL = `${BASE_URL}/hubs/chat`;

class SignalRService {
    // Two separate connections
    private usbConnection: signalR.HubConnection | null = null;
    private chatConnection: signalR.HubConnection | null = null;

    // Callbacks
    private onRequestReceivedCallbacks: ((request: UsbRequest) => void)[] = [];
    private onConnectedCallbacks: (() => void)[] = [];
    private onDisconnectedCallbacks: (() => void)[] = [];

    // Promises to handle race conditions
    private usbConnectionPromise: Promise<void> | null = null;
    private chatConnectionPromise: Promise<void> | null = null;

    // --------------------------------------------------------------------------------
    // Connection Logic
    // --------------------------------------------------------------------------------

    async connect(): Promise<void> {
        const promises = [];
        promises.push(this.connectUsb().catch(err => console.error('USB Hub Connect Error:', err)));
        promises.push(this.connectChat().catch(err => console.error('Chat Hub Connect Error:', err)));

        await Promise.all(promises);
    }

    private async connectUsb(): Promise<void> {
        if (this.usbConnection?.state === signalR.HubConnectionState.Connected) return;
        if (this.usbConnectionPromise) return this.usbConnectionPromise;

        this.usbConnectionPromise = (async () => {
            try {
                if (!this.usbConnection) {
                    this.usbConnection = new signalR.HubConnectionBuilder()
                        .withUrl(USB_HUB_URL, {
                            accessTokenFactory: () => localStorage.getItem('token') || ''
                        })
                        .withAutomaticReconnect()
                        .configureLogging(signalR.LogLevel.Warning)
                        .build();
                    this.setupUsbListeners();
                }
                if (this.usbConnection.state === signalR.HubConnectionState.Disconnected) {
                    await this.usbConnection.start();
                    console.log('SignalR [USB]: Connected');
                    this.onConnectedCallbacks.forEach(cb => cb());
                }
            } catch (e) {
                console.error('SignalR [USB] Failed', e);
            } finally { this.usbConnectionPromise = null; }
        })();
        return this.usbConnectionPromise;
    }

    private async connectChat(): Promise<void> {
        if (this.chatConnection?.state === signalR.HubConnectionState.Connected) return;
        if (this.chatConnectionPromise) return this.chatConnectionPromise;

        this.chatConnectionPromise = (async () => {
            try {
                if (!this.chatConnection) {
                    this.chatConnection = new signalR.HubConnectionBuilder()
                        .withUrl(CHAT_HUB_URL, {
                            accessTokenFactory: () => {
                                return localStorage.getItem('chatToken') || localStorage.getItem('token') || '';
                            }
                        })
                        .withAutomaticReconnect()
                        .configureLogging(signalR.LogLevel.Warning)
                        .build();
                    this.setupChatListeners();
                }
                if (this.chatConnection.state === signalR.HubConnectionState.Disconnected) {
                    await this.chatConnection.start();
                    console.log('SignalR [Chat]: Connected');
                    this.onConnectedCallbacks.forEach(cb => cb());
                }
            } catch (e) {
                console.error('SignalR [Chat] Failed', e);
                // Do not throw, keep partial connection
            } finally { this.chatConnectionPromise = null; }
        })();
        return this.chatConnectionPromise;
    }

    async disconnect(): Promise<void> {
        if (this.usbConnection) await this.usbConnection.stop();
        if (this.chatConnection) await this.chatConnection.stop();
        this.usbConnection = null;
        this.chatConnection = null;
    }

    private setupUsbListeners() {
        if (!this.usbConnection) return;
        this.usbConnection.on('NewUsbRequest', (request: UsbRequest) => {
            console.log('USB Request:', request);
            this.onRequestReceivedCallbacks.forEach(cb => cb(request));
        });
    }

    private setupChatListeners() {
        if (!this.chatConnection) return;
        // Listeners are mainly set by UI components via proxy methods below
    }

    onRequestReceived(callback: (request: UsbRequest) => void) { this.onRequestReceivedCallbacks.push(callback); }
    offRequestReceived(callback: (request: UsbRequest) => void) { this.onRequestReceivedCallbacks = this.onRequestReceivedCallbacks.filter(cb => cb !== callback); }

    onConnected(callback: () => void) { this.onConnectedCallbacks.push(callback); }
    onDisconnected(callback: () => void) { this.onDisconnectedCallbacks.push(callback); }

    isConnected(): boolean {
        const usbConnected = this.usbConnection?.state === signalR.HubConnectionState.Connected;
        const chatConnected = this.chatConnection?.state === signalR.HubConnectionState.Connected;
        return usbConnected || chatConnected;
    }

    // --------------------------------------------------------------------------------
    // CHAT / VIDEO Methods (Targeting ChatHub)
    // --------------------------------------------------------------------------------

    async callUser(targetUserId: string, offer: any, callerName: string): Promise<void> {
        if (!this.chatConnection) return;
        await this.chatConnection.invoke('CallUser', targetUserId, offer, callerName);
    }

    async answerCall(targetUserId: string, answer: any): Promise<void> {
        if (!this.chatConnection) return;
        await this.chatConnection.invoke('AnswerCall', targetUserId, answer);
    }

    async sendIceCandidate(targetUserId: string, candidate: any): Promise<void> {
        if (!this.chatConnection) return;
        await this.chatConnection.invoke('SendIceCandidate', targetUserId, candidate);
    }

    async rejectCall(targetUserId: string): Promise<void> {
        if (!this.chatConnection) return;
        await this.chatConnection.invoke('RejectCall', targetUserId);
    }

    async joinVideoRoom(roomCode: string): Promise<void> {
        if (!this.chatConnection) return;
        await this.chatConnection.invoke('JoinVideoRoom', roomCode);
    }

    async leaveVideoRoom(roomCode: string): Promise<void> {
        if (!this.chatConnection) return;
        await this.chatConnection.invoke('LeaveVideoRoom', roomCode);
    }

    async signalWebRTC(targetUserId: string, signalData: any): Promise<void> {
        if (!this.chatConnection) {
            console.error('❌ SignalR: Cannot signal, no connection!');
            return;
        }
        console.log(`📤 SignalR: Sending ${signalData.type || 'candidate'} to ${targetUserId}`);
        try {
            await this.chatConnection.invoke('SignalWebRTC', targetUserId, signalData);
        } catch (err) {
            console.error('❌ SignalR: Send Failed', err);
        }
    }

    // --------------------------------------------------------------------------------
    // CHAT Event Proxies (Must check instance existence!)
    // --------------------------------------------------------------------------------
    // Note: If connection is null, these throw. But connect() ensures connection.
    // If connection re-connects, these handlers might be lost if not re-applied?
    // SignalR client usually keeps handlers across reconnects (but not re-initializations).
    // Since we re-create `new HubConnectionBuilder` ONLY if null, we are safe.

    onCallReceived(callback: (data: { callerId: string, callerName: string, offer: any }) => void): void {
        this.chatConnection?.on('OnCallReceived', callback);
    }
    onCallAnswered(callback: (data: { responderId: string, answer: any }) => void): void {
        this.chatConnection?.on('OnCallAnswered', callback);
    }
    onIceCandidateReceived(callback: (data: { senderId: string, candidate: any }) => void): void {
        this.chatConnection?.on('OnIceCandidateReceived', callback);
    }
    onCallRejected(callback: (data: { rejectorId: string }) => void): void {
        this.chatConnection?.on('OnCallRejected', callback);
    }
    onUserOffline(callback: (targetUserId: string) => void): void {
        this.chatConnection?.on('OnUserOffline', callback);
        this.chatConnection?.on('useroffline', callback); // Handle lowercase warning
        this.chatConnection?.on('UserOffline', callback);
    }

    onUserOnline(callback: (targetUserId: string) => void): void {
        this.chatConnection?.on('UserOnline', callback);
        this.chatConnection?.on('useronline', callback); // Handle lowercase warning
    }

    onReceiveMessage(callback: (message: any) => void): void {
        this.chatConnection?.on('ReceiveMessage', callback);
    }

    offReceiveMessage(callback: (message: any) => void): void {
        this.chatConnection?.off('ReceiveMessage', callback);
    }

    onUserJoinedVideo(callback: (data: { username: string, userId: string }) => void): void {
        this.chatConnection?.on('UserJoinedVideo', (username, userId) => callback({ username, userId }));
    }
    onUserLeftVideo(callback: (data: { username: string, userId: string }) => void): void {
        this.chatConnection?.on('UserLeftVideo', (username, userId) => callback({ username, userId }));
    }
    onReceiveSignalWebRTC(callback: (data: { senderId: string, signalData: any }) => void): void {
        this.chatConnection?.on('ReceiveSignalWebRTC', (senderId, signalData) => callback({ senderId, signalData }));
    }
}

export const signalRService = new SignalRService();
export default signalRService;
