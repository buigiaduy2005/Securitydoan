import React, { useRef, useState, useEffect } from 'react';
import { Modal, Button, message, Spin, Space, Alert } from 'antd';
import { CameraOutlined, CloseOutlined } from '@ant-design/icons';
// import * as faceapi from 'face-api.js';
import { loadFaceApiModels, detectFace, descriptorToString } from '../utils/faceApiUtils';
import { chatApi } from '../services/chatApi';

interface FaceLoginModalProps {
    visible: boolean;
    onClose: () => void;
    onSuccess: (userData: any) => void;
}

const FaceLoginModal: React.FC<FaceLoginModalProps> = ({ visible, onClose, onSuccess }) => {
    const videoRef = useRef<HTMLVideoElement>(null);
    const [loadingModels, setLoadingModels] = useState(true);
    const [detecting, setDetecting] = useState(false);
    const [stream, setStream] = useState<MediaStream | null>(null);
    const [isSuccess, setIsSuccess] = useState(false);

    useEffect(() => {
        if (visible) {
            startCamera();
        } else {
            stopCamera();
        }
    }, [visible]);

    const startCamera = async () => {
        setLoadingModels(true);
        setIsSuccess(false);

        const modelsLoaded = await loadFaceApiModels();
        if (!modelsLoaded) {
            message.error('Failed to load Face Recognition models');
            setLoadingModels(false);
            return;
        }
        setLoadingModels(false);

        try {
            const mediaStream = await navigator.mediaDevices.getUserMedia({ video: true });
            setStream(mediaStream);
            if (videoRef.current) {
                videoRef.current.srcObject = mediaStream;
            }
        } catch (error) {
            console.error('Camera error:', error);
            message.error('Unable to access camera');
        }
    };

    const stopCamera = () => {
        if (stream) {
            stream.getTracks().forEach(track => track.stop());
            setStream(null);
        }
    };

    // Auto-scan loop
    useEffect(() => {
        let interval: NodeJS.Timeout;

        if (visible && stream && videoRef.current && !loadingModels && !isSuccess) {
            interval = setInterval(async () => {
                if (detecting || !videoRef.current) return;

                setDetecting(true);
                try {
                    // 1. Detect Face
                    const detection = await detectFace(videoRef.current);

                    if (detection) {
                        try {
                            // 2. Attempt Login
                            const descriptorStr = descriptorToString(detection.descriptor);
                            const user = await chatApi.loginWithFace(descriptorStr);

                            // Success!
                            message.success(`Welcome back, ${user.fullName}!`);
                            setIsSuccess(true);
                            onSuccess(user);
                            stopCamera(); // Stop immediately
                        } catch (loginError) {
                            // Login failed (Face not recognized) - Silent fail to keep scanning
                            // console.log('Face not matched');
                        }
                    }
                } catch (error) {
                    console.error('Detection cycle error:', error);
                } finally {
                    setDetecting(false);
                }
            }, 1000); // Scan every 1 second
        }

        return () => {
            if (interval) clearInterval(interval);
        }
    }, [visible, stream, loadingModels, isSuccess, detecting]);

    return (
        <Modal
            title="Login with FaceID"
            open={visible}
            onCancel={onClose}
            footer={null}
            width={500}
            destroyOnClose
        >
            <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 16 }}>
                {loadingModels ? (
                    <Spin tip="Loading AI Models..." size="large" />
                ) : (
                    <div style={{ position: 'relative', width: 400, height: 300, background: '#000', borderRadius: 8, overflow: 'hidden' }}>
                        <video
                            ref={videoRef}
                            autoPlay
                            muted
                            width={400}
                            height={300}
                            style={{ objectFit: 'cover' }}
                        />
                        {/* Scan line animation */}
                        <div className="scan-line" style={{
                            position: 'absolute',
                            top: 0,
                            left: 0,
                            width: '100%',
                            height: '2px',
                            background: '#52c41a',
                            boxShadow: '0 0 10px #52c41a',
                            animation: 'scan 2s linear infinite',
                            display: stream ? 'block' : 'none'
                        }} />
                    </div>
                )}

                <div style={{ textAlign: 'center' }}>
                    <p>Scanning... Look directly at the camera.</p>
                </div>

                <style>{`
                    @keyframes scan {
                        0% { top: 0%; opacity: 0; }
                        10% { opacity: 1; }
                        90% { opacity: 1; }
                        100% { top: 100%; opacity: 0; }
                    }
                `}</style>
            </div>
        </Modal>
    );
};

export default FaceLoginModal;
