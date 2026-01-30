import React, { useEffect, useRef, useState } from 'react';
import { Button, Card, Typography, Space, Row, Col, message, Tooltip } from 'antd';
import {
    AudioMutedOutlined, AudioOutlined,
    PhoneOutlined, CopyOutlined
} from '@ant-design/icons';
import { useParams, useNavigate } from 'react-router-dom';
import signalRService from '../services/signalr';

const { Title } = Typography;

const VideoConferencePage: React.FC = () => {
    const { roomId } = useParams<{ roomId: string }>();
    const navigate = useNavigate();
    const [localStream, setLocalStream] = useState<MediaStream | null>(null);
    // Use 'peers' to track connection state, 'remoteStreams' for actual video
    const [peers, setPeers] = useState<{ userId: string, status: string }[]>([]);
    const [remoteStreams, setRemoteStreams] = useState<{ [userId: string]: MediaStream }>({});
    const [isMuted, setIsMuted] = useState(false);
    const [debugLogs, setDebugLogs] = useState<string[]>([]);
    const addLog = (msg: string) => setDebugLogs(prev => [msg, ...prev].slice(0, 20));

    const localVideoRef = useRef<HTMLVideoElement>(null);
    const peersRef = useRef<{ [userId: string]: RTCPeerConnection }>({});
    const localStreamRef = useRef<MediaStream | null>(null);

    const iceServers = {
        iceServers: [
            { urls: 'stun:stun.l.google.com:19302' },
            { urls: 'stun:stun1.l.google.com:19302' }
        ]
    };

    useEffect(() => {
        if (!roomId) {
            message.error('Mã phòng không hợp lệ');
            navigate('/chat');
            return;
        }

        initializeRoom();

        return () => {
            leaveRoom();
        };
    }, [roomId]);

    const initializeRoom = async () => {
        try {
            console.log('--- Initializing Room ---');
            // ... (Auth check)

            // ... (API Join)

            // 2. Get Media
            try {
                const stream = await navigator.mediaDevices.getUserMedia({ video: true, audio: true });
                console.log('✅ Local Media Acquired');
                setLocalStream(stream);
                localStreamRef.current = stream;
                if (localVideoRef.current) localVideoRef.current.srcObject = stream;
            } catch (mediaError: any) {
                console.error('❌ Media Error:', mediaError);
                if (mediaError.name === 'NotReadableError') {
                    message.error('Camera/Mic đang được sử dụng ở tab khác!');
                } else {
                    message.warning('Không thể truy cập Camera/Microphone.');
                }
            }

            // 3. Connect SignalR
            await signalRService.connect();
            await signalRService.joinVideoRoom(roomId!);
            console.log('✅ Connected to SignalR Room');

            // Listeners
            signalRService.onUserJoinedVideo(async ({ userId }) => {
                console.log(`👤 User Joined: ${userId}`);
                message.info(`Người dùng đã tham gia: ${userId}`);
                await createPeer(userId, true);
            });

            signalRService.onUserLeftVideo(({ userId }) => {
                console.log(`👋 User Left: ${userId}`);
                removePeer(userId);
            });

            signalRService.onReceiveSignalWebRTC(async ({ senderId, signalData }) => {
                // console.log(`📩 Signal from ${senderId}:`, signalData.type || 'candidate');
                const signal = signalData as any;
                if (signal.type === 'offer') await handleOffer(senderId, signal);
                else if (signal.type === 'answer') await handleAnswer(senderId, signal);
                else if (signal.candidate) await handleCandidate(senderId, signal.candidate); // FIXED: Pass inner candidate object
            });

        } catch (error: any) {
            console.error('❌ Init Failed:', error);
            message.error('Lỗi khi vào phòng');
        }
    };

    // Reliable Video Attachment
    useEffect(() => {
        if (localVideoRef.current && localStream) {
            localVideoRef.current.srcObject = localStream;
        }
    }, [localStream]);

    // ... (createPeer and handlers)

    // Update createPeer to expose ICE state in UI
    const createPeer = async (targetUserId: string, initiator: boolean) => {
        if (peersRef.current[targetUserId]) return peersRef.current[targetUserId];
        console.log(`🛠️ Creating Peer for TARGET: '${targetUserId}' (len: ${targetUserId.length})`);
        addLog(`Creating Peer for: ${targetUserId}`);

        const pc = new RTCPeerConnection(iceServers);

        // Initial UI State
        setPeers(prev => [...prev, { userId: targetUserId, status: 'Checking Connection...' }]);

        pc.onicecandidate = (event) => {
            if (event.candidate) {
                const ip = event.candidate.candidate.split(' ')[4];
                addLog(`My ICE: ${event.candidate.type} - ${ip}`);
                signalRService.signalWebRTC(targetUserId, { candidate: event.candidate });
            }
        };

        pc.oniceconnectionstatechange = () => {
            console.log(`📶 ICE State (${targetUserId}): ${pc.iceConnectionState}`);
            addLog(`ICE State (${targetUserId}): ${pc.iceConnectionState}`);
            setPeers(prev => prev.map(p => p.userId === targetUserId ? { ...p, status: pc.iceConnectionState } : p));
        };

        pc.onconnectionstatechange = () => {
            console.log(`🔗 Connection State (${targetUserId}): ${pc.connectionState}`);
        };

        pc.ontrack = (event) => {
            console.log(`🎥 Remote Track from ${targetUserId}`, event.streams[0]);
            setRemoteStreams(prev => ({ ...prev, [targetUserId]: event.streams[0] }));
        };

        if (localStreamRef.current) {
            localStreamRef.current.getTracks().forEach(track => pc.addTrack(track, localStreamRef.current!));
        }

        peersRef.current[targetUserId] = pc;

        if (initiator) {
            const offer = await pc.createOffer();
            await pc.setLocalDescription(offer);
            await signalRService.signalWebRTC(targetUserId, offer);
        }

        return pc;
    };

    const handleOffer = async (senderId: string, offer: any) => {
        console.log(`📥 Received Offer from ${senderId}`);
        const pc = await createPeer(senderId, false);
        await pc.setRemoteDescription(new RTCSessionDescription(offer));
        const answer = await pc.createAnswer();
        await pc.setLocalDescription(answer);
        console.log(`📤 Sending Answer to ${senderId}`);
        await signalRService.signalWebRTC(senderId, answer);
    };

    const handleAnswer = async (senderId: string, answer: any) => {
        console.log(`📥 Received Answer from ${senderId}`);
        const pc = peersRef.current[senderId];
        if (pc) await pc.setRemoteDescription(new RTCSessionDescription(answer));
    };

    const handleCandidate = async (senderId: string, candidate: any) => {
        const ip = candidate.candidate.split(' ')[4];
        addLog(`Rx ICE from ${senderId}: ${ip}`);
        const pc = peersRef.current[senderId];
        if (pc) await pc.addIceCandidate(new RTCIceCandidate(candidate));
    };

    const removePeer = (userId: string) => {
        if (peersRef.current[userId]) {
            peersRef.current[userId].close();
            delete peersRef.current[userId];
        }
        setPeers(prev => prev.filter(p => p.userId !== userId));
        setRemoteStreams(prev => {
            const newStreams = { ...prev };
            delete newStreams[userId];
            return newStreams;
        });
    };

    const leaveRoom = () => {
        // ... (stop tracks)
        if (localStreamRef.current) {
            localStreamRef.current.getTracks().forEach(track => track.stop());
        }
        Object.keys(peersRef.current).forEach(userId => removePeer(userId));
        signalRService.leaveVideoRoom(roomId!);
        navigate('/chat');
    };

    // ... (toggleMute, copyCode)
    const toggleMute = () => {
        if (localStreamRef.current) {
            localStreamRef.current.getAudioTracks().forEach(t => t.enabled = !t.enabled);
            setIsMuted(!isMuted);
        }
    };

    const copyCode = () => {
        navigator.clipboard.writeText(roomId || '');
        message.success('Đã sao chép mã phòng!');
    };


    return (
        <div style={{ height: '100vh', background: '#202124', display: 'flex', flexDirection: 'column' }}>
            {/* Header */}
            {/* ... (Header remains same) */}
            <div style={{
                padding: '16px 24px',
                background: '#202124',
                color: '#fff',
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                borderBottom: '1px solid #3c4043',
                flexShrink: 0
            }}>
                <Space>
                    <Title level={4} style={{ color: '#fff', margin: 0 }}>Phòng: {roomId}</Title>
                    <Tooltip title="Sao chép mã phòng">
                        <Button type="text" icon={<CopyOutlined style={{ color: '#fff' }} />} onClick={copyCode} />
                    </Tooltip>
                </Space>
                <Space>
                    <Button
                        shape="circle"
                        size="large"
                        icon={isMuted ? <AudioMutedOutlined /> : <AudioOutlined />}
                        onClick={toggleMute}
                        danger={isMuted}
                        style={{ background: isMuted ? '#d93025' : '#3c4043', borderColor: 'transparent', color: '#fff' }}
                    />
                    <Button
                        type="primary"
                        shape="round"
                        size="large"
                        danger
                        icon={<PhoneOutlined rotate={135} />}
                        onClick={leaveRoom}
                    >
                        Kết thúc
                    </Button>
                </Space>
            </div>

            {/* Main Content */}
            <div style={{ padding: 24, overflow: 'auto', flex: 1 }}>
                <Row gutter={[16, 16]} justify="center">
                    {/* Local User */}
                    <Col xs={24} sm={12} md={8} lg={6}>
                        <Card
                            styles={{ body: { padding: 0, height: 250, background: '#000', position: 'relative' } }}
                            style={{ borderRadius: 8, overflow: 'hidden', border: 'none' }}
                        >
                            <video
                                ref={localVideoRef}
                                autoPlay
                                playsInline
                                muted
                                style={{ width: '100%', height: '100%', objectFit: 'cover', transform: 'scaleX(-1)' }}
                            />
                            <div style={{ position: 'absolute', bottom: 8, left: 8, color: '#fff', background: 'rgba(0,0,0,0.5)', padding: '2px 8px', borderRadius: 4 }}>
                                Bạn {isMuted && '(Đã tắt mic)'}
                            </div>
                        </Card>
                    </Col>

                    {/* Remote Peers (Render from 'peers' state to show connecting status) */}
                    {peers.map(peer => {
                        const stream = remoteStreams[peer.userId];
                        return (
                            <Col key={peer.userId} xs={24} sm={12} md={8} lg={6}>
                                <Card
                                    styles={{ body: { padding: 0, height: 250, background: '#000', position: 'relative' } }}
                                    style={{ borderRadius: 8, overflow: 'hidden', border: 'none' }}
                                >
                                    {stream ? (
                                        <VideoPlayer stream={stream} />
                                    ) : (
                                        <div style={{ height: '100%', display: 'flex', alignItems: 'center', justifyContent: 'center', color: '#fff' }}>
                                            <Space direction="vertical">
                                                <div className="antd-loading-spinner" /> {/* Or simple text */}
                                                <div>{peer.status}</div>
                                            </Space>
                                        </div>
                                    )}
                                    <div style={{ position: 'absolute', bottom: 8, left: 8, color: '#fff', background: 'rgba(0,0,0,0.5)', padding: '2px 8px', borderRadius: 4 }}>
                                        {peer.userId}
                                    </div>
                                </Card>
                            </Col>
                        );
                    })}
                </Row>
            </div>

            {/* DEBUG PANEL */}
            <div style={{ height: 150, background: '#000', color: '#0f0', overflow: 'auto', padding: 10, fontSize: 12, borderTop: '1px solid #333' }}>
                <strong>Network Debug Log:</strong>
                {(debugLogs || []).map((log, i) => <div key={i}>{log}</div>)}
            </div>
        </div>
    );
};

const VideoPlayer: React.FC<{ stream: MediaStream }> = ({ stream }) => {
    const videoRef = useRef<HTMLVideoElement>(null);
    useEffect(() => {
        if (videoRef.current && stream) {
            videoRef.current.srcObject = stream;
            videoRef.current.play().catch(e => console.error("Autoplay failed:", e));
        }
    }, [stream]);
    return (
        <video
            ref={videoRef}
            autoPlay
            playsInline
            controls // Add controls for debugging
            style={{ width: '100%', height: '100%', objectFit: 'cover' }}
        />
    );
};

export default VideoConferencePage;
