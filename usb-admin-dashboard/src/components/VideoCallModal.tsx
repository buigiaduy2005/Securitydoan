import React, { useEffect, useRef, useState } from 'react';
import { Modal, Button, message } from 'antd';
import { PhoneOutlined, AudioMutedOutlined, AudioOutlined } from '@ant-design/icons';
import signalRService from '../services/signalr';

interface VideoCallModalProps {
    visible: boolean;
    onClose: () => void;
    targetUserId?: string; // If calling
    targetUserName?: string;
    isIncomingCall?: boolean;
    incomingCallerId?: string;
    incomingCallerName?: string;
    incomingOffer?: any;
}

const VideoCallModal: React.FC<VideoCallModalProps> = ({
    visible,
    onClose,
    targetUserId,
    targetUserName,
    isIncomingCall,
    incomingCallerId,
    incomingCallerName,
    incomingOffer
}) => {
    const [messageApi, contextHolder] = message.useMessage();
    const [localStream, setLocalStream] = useState<MediaStream | null>(null);
    const [remoteStream, setRemoteStream] = useState<MediaStream | null>(null);
    const [isMuted, setIsMuted] = useState(false);
    const [callStatus, setCallStatus] = useState<string>('');

    const localVideoRef = useRef<HTMLVideoElement>(null);
    const remoteVideoRef = useRef<HTMLVideoElement>(null);
    const peerConnection = useRef<RTCPeerConnection | null>(null);

    const iceServers = {
        iceServers: [
            { urls: 'stun:stun.l.google.com:19302' },
            { urls: 'stun:stun1.l.google.com:19302' }
        ]
    };

    useEffect(() => {
        if (visible) {
            startLocalStream().then(() => {
                if (isIncomingCall && incomingOffer) {
                    setCallStatus(`Incoming call from ${incomingCallerName}...`);
                } else if (targetUserId) {
                    setCallStatus(`Calling ${targetUserName}...`);
                    startCall();
                }
            });
        } else {
            endCall();
        }
    }, [visible]);

    useEffect(() => {
        if (localStream && localVideoRef.current) {
            localVideoRef.current.srcObject = localStream;
        }
    }, [localStream]);

    useEffect(() => {
        if (remoteStream && remoteVideoRef.current) {
            remoteVideoRef.current.srcObject = remoteStream;
        }
    }, [remoteStream]);

    // Setup SignalR Listeners
    useEffect(() => {
        signalRService.onCallAnswered(async ({ answer }) => {
            if (peerConnection.current) {
                console.log('Call Answered, setting remote desc');
                await peerConnection.current.setRemoteDescription(new RTCSessionDescription(answer));
                setCallStatus('Connected');
            }
        });

        signalRService.onIceCandidateReceived(async ({ candidate }) => {
            if (peerConnection.current) {
                console.log('ICE Candidate received');
                await peerConnection.current.addIceCandidate(new RTCIceCandidate(candidate));
            }
        });

        signalRService.onCallRejected(() => {
            setTimeout(() => {
                messageApi.info('Call rejected/ended');
                onClose();
            }, 0);
        });

        signalRService.onUserOffline(() => {
            setTimeout(() => {
                messageApi.warning('User is offline');
                onClose();
            }, 0);
        });

        return () => {
            // Cleanup listeners is tricky with current implementation as generic off is not exposed properly
            // Ideally we need offCallAnswered methods etc. For now we assume component unmount handles disconnect logic mainly.
        };
    }, []);

    const startLocalStream = async () => {
        try {
            if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
                throw new Error("Browser does not support getUserMedia");
            }
            const stream = await navigator.mediaDevices.getUserMedia({ video: true, audio: true });
            setLocalStream(stream);
            return stream;
        } catch (error) {
            console.error('Error accessing media devices:', error);
            messageApi.error('Cannot access Camera/Microphone. Check connection (HTTPS/Localhost).');
            return null;
        }
    };

    const createPeerConnection = () => {
        const pc = new RTCPeerConnection(iceServers);

        pc.onicecandidate = (event) => {
            if (event.candidate) {
                const target = isIncomingCall ? incomingCallerId : targetUserId;
                if (target) {
                    signalRService.sendIceCandidate(target, event.candidate);
                }
            }
        };

        pc.ontrack = (event) => {
            console.log('Remote track received');
            setRemoteStream(event.streams[0]);
        };

        if (localStream) {
            localStream.getTracks().forEach(track => pc.addTrack(track, localStream));
        }

        peerConnection.current = pc;
        return pc;
    };

    const startCall = async () => {
        if (!targetUserId) return;
        const pc = createPeerConnection();
        const offer = await pc.createOffer();
        await pc.setLocalDescription(offer);

        await signalRService.callUser(targetUserId, offer, 'Admin'); // Ideally replace 'Admin' with actual name
        console.log('Offer sent to', targetUserId);
    };

    const handleAnswerCall = async () => {
        if (!incomingCallerId || !incomingOffer) return;
        const pc = createPeerConnection();

        await pc.setRemoteDescription(new RTCSessionDescription(incomingOffer));
        const answer = await pc.createAnswer();
        await pc.setLocalDescription(answer);

        await signalRService.answerCall(incomingCallerId, answer);
        setCallStatus('Connected');
        console.log('Answer sent to', incomingCallerId);
    };

    const endCall = () => {
        if (localStream) {
            localStream.getTracks().forEach(track => track.stop());
            setLocalStream(null);
        }
        if (peerConnection.current) {
            peerConnection.current.close();
            peerConnection.current = null;
        }
        setRemoteStream(null);

        // Notify other party?
        const target = isIncomingCall ? incomingCallerId : targetUserId;
        if (target) {
            signalRService.rejectCall(target);
        }
    };

    const toggleMute = () => {
        if (localStream) {
            localStream.getAudioTracks().forEach(track => track.enabled = !track.enabled);
            setIsMuted(!isMuted);
        }
    };

    return (
        <Modal
            title={isIncomingCall ? "Incoming Call" : "Video Call"}
            open={visible}
            onCancel={onClose} // This handles X button, calls endCall via useEffect cleanup or explicitly?
            footer={null}
            width={800}
            destroyOnHidden
            maskClosable={false}
        >
            {contextHolder}
            <div style={{ position: 'relative', height: 500, background: '#000', borderRadius: 8, overflow: 'hidden' }}>
                {/* Remote Video (Full) */}
                <video
                    ref={remoteVideoRef}
                    autoPlay
                    playsInline
                    style={{ width: '100%', height: '100%', objectFit: 'cover' }}
                />
                {!remoteStream && (
                    <div style={{ position: 'absolute', top: '50%', left: '50%', transform: 'translate(-50%, -50%)', color: '#fff' }}>
                        {callStatus || 'Waiting...'}
                    </div>
                )}

                {/* Local Video (PiP) */}
                <div style={{
                    position: 'absolute',
                    top: 20,
                    right: 20,
                    width: 160,
                    height: 120,
                    background: '#333',
                    borderRadius: 8,
                    overflow: 'hidden',
                    border: '2px solid #fff'
                }}>
                    <video
                        ref={localVideoRef}
                        autoPlay
                        playsInline
                        muted
                        style={{ width: '100%', height: '100%', objectFit: 'cover' }}
                    />
                </div>

                {/* Controls */}
                <div style={{
                    position: 'absolute',
                    bottom: 20,
                    left: '50%',
                    transform: 'translateX(-50%)',
                    display: 'flex',
                    gap: 16
                }}>
                    {isIncomingCall && !peerConnection.current ? (
                        <Button type="primary" shape="circle" icon={<PhoneOutlined />} size="large" style={{ background: '#52c41a' }} onClick={handleAnswerCall} />
                    ) : null}

                    <Button
                        shape="circle"
                        icon={isMuted ? <AudioMutedOutlined /> : <AudioOutlined />}
                        size="large"
                        onClick={toggleMute}
                        danger={isMuted}
                    />

                    <Button
                        type="primary"
                        shape="circle"
                        icon={<PhoneOutlined rotate={135} />}
                        size="large"
                        danger
                        onClick={() => { endCall(); onClose(); }}
                    />
                </div>
            </div>
        </Modal>
    );
};

export default VideoCallModal;
