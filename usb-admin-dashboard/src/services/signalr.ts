import * as signalR from '@microsoft/signalr';
import type { UsbRequest } from './api';

const HUB_URL = 'http://localhost:5000/hubs/usb';

class SignalRService {
    private connection: signalR.HubConnection | null = null;
    private onRequestReceivedCallbacks: ((request: UsbRequest) => void)[] = [];
    private onConnectedCallbacks: (() => void)[] = [];
    private onDisconnectedCallbacks: (() => void)[] = [];

    async connect(): Promise<void> {
        const token = localStorage.getItem('token');

        this.connection = new signalR.HubConnectionBuilder()
            .withUrl(HUB_URL, {
                accessTokenFactory: () => token || '',
            })
            .withAutomaticReconnect([0, 2000, 10000, 30000])
            .configureLogging(signalR.LogLevel.Information)
            .build();

        // Handle incoming USB requests (Event name: NewUsbRequest)
        this.connection.on('NewUsbRequest', (request: UsbRequest) => {
            console.log('USB Request received:', request);
            this.onRequestReceivedCallbacks.forEach(callback => callback(request));
        });

        this.connection.onreconnecting(() => {
            console.log('SignalR: Reconnecting...');
        });

        this.connection.onreconnected(() => {
            console.log('SignalR: Reconnected');
            this.onConnectedCallbacks.forEach(callback => callback());
        });

        this.connection.onclose(() => {
            console.log('SignalR: Connection closed');
            this.onDisconnectedCallbacks.forEach(callback => callback());
        });

        try {
            await this.connection.start();
            console.log('SignalR: Connected successfully');
            this.onConnectedCallbacks.forEach(callback => callback());
        } catch (error) {
            console.error('SignalR: Connection failed', error);
            throw error;
        }
    }

    // Backend handles group joining automatically based on Role
    private async joinAdminGroup(): Promise<void> {
        // No-op
    }

    async disconnect(): Promise<void> {
        if (this.connection) {
            await this.connection.stop();
            this.connection = null;
        }
    }

    onRequestReceived(callback: (request: UsbRequest) => void): void {
        this.onRequestReceivedCallbacks.push(callback);
    }

    offRequestReceived(callback: (request: UsbRequest) => void): void {
        this.onRequestReceivedCallbacks = this.onRequestReceivedCallbacks.filter(cb => cb !== callback);
    }

    onConnected(callback: () => void): void {
        this.onConnectedCallbacks.push(callback);
    }

    onDisconnected(callback: () => void): void {
        this.onDisconnectedCallbacks.push(callback);
    }

    isConnected(): boolean {
        return this.connection?.state === signalR.HubConnectionState.Connected;
    }
    // Signaling Methods
    async callUser(targetUserId: string, offer: any, callerName: string): Promise<void> {
        if (!this.connection) return;
        await this.connection.invoke('CallUser', targetUserId, offer, callerName);
    }

    async answerCall(targetUserId: string, answer: any): Promise<void> {
        if (!this.connection) return;
        await this.connection.invoke('AnswerCall', targetUserId, answer);
    }

    async sendIceCandidate(targetUserId: string, candidate: any): Promise<void> {
        if (!this.connection) return;
        await this.connection.invoke('SendIceCandidate', targetUserId, candidate);
    }

    async rejectCall(targetUserId: string): Promise<void> {
        if (!this.connection) return;
        await this.connection.invoke('RejectCall', targetUserId);
    }

    // Call Events
    onCallReceived(callback: (data: { callerId: string, callerName: string, offer: any }) => void): void {
        this.connection?.on('OnCallReceived', callback);
    }

    onCallAnswered(callback: (data: { responderId: string, answer: any }) => void): void {
        this.connection?.on('OnCallAnswered', callback);
    }

    onIceCandidateReceived(callback: (data: { senderId: string, candidate: any }) => void): void {
        this.connection?.on('OnIceCandidateReceived', callback);
    }

    onCallRejected(callback: (data: { rejectorId: string }) => void): void {
        this.connection?.on('OnCallRejected', callback);
    }

    onUserOffline(callback: (targetUserId: string) => void): void {
        this.connection?.on('OnUserOffline', callback);
    }
}

export const signalRService = new SignalRService();
export default signalRService;
