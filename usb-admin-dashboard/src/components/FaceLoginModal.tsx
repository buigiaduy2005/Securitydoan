import React, { useRef, useState, useEffect } from 'react';
import { Modal, Button, message, Spin } from 'antd';
// import * as faceapi from 'face-api.js';
import { loadFaceApiModels, detectFace, descriptorToString, createMotionDetector } from '../utils/faceApiUtils';
import { chatApi } from '../services/chatApi';

interface FaceLoginModalProps {
    visible: boolean;
    onClose: () => void;
    onSuccess: (userData: any) => void;
}

const FaceLoginModal: React.FC<FaceLoginModalProps> = ({ visible, onClose, onSuccess }) => {
    const [messageApi, contextHolder] = message.useMessage();
    const videoRef = useRef<HTMLVideoElement>(null);
    const [loadingModels, setLoadingModels] = useState(true);
    const [detecting, setDetecting] = useState(false);
    const [stream, setStream] = useState<MediaStream | null>(null);
    const [isSuccess, setIsSuccess] = useState(false);

    // Liveness State
    const [livenessPassed, setLivenessPassed] = useState(false);
    const [progress, setProgress] = useState(0);
    const [instruction, setInstruction] = useState('Đang khởi động camera...');

    // Refs
    const motionDetectorRef = useRef<any>(null);
    const holdStartTimeRef = useRef<number | null>(null);

    useEffect(() => {
        if (visible) {
            setLivenessPassed(false);
            setProgress(0);
            setInstruction('Đang tải AI...');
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
            messageApi.error('Failed to load Face Recognition models');
            setLoadingModels(false);
            return;
        }
        setLoadingModels(false);
        setInstruction('Nhìn vào camera và GIƠ TAY / VẪY TAY để xác minh');

        // Init motion detector
        motionDetectorRef.current = createMotionDetector();

        try {
            const mediaStream = await navigator.mediaDevices.getUserMedia({ video: true });
            setStream(mediaStream);
            if (videoRef.current) {
                videoRef.current.srcObject = mediaStream;
            }
        } catch (error: any) {
            console.error('Camera error:', error);
            if (error.name === 'NotAllowedError' || error.name === 'PermissionDeniedError') {
                messageApi.error('Quyền truy cập Camera bị từ chối. Vui lòng cấp quyền trong cài đặt trình duyệt.');
            } else {
                messageApi.error('Không thể truy cập Camera. Hãy kiểm tra kết nối HTTPS.');
            }
        }
    };

    const stopCamera = () => {
        if (stream) {
            stream.getTracks().forEach(track => track.stop());
            setStream(null);
        }
        motionDetectorRef.current = null;
        holdStartTimeRef.current = null;
    };

    // Main Loop: Motion Check -> Then Face Auth
    useEffect(() => {
        let interval: ReturnType<typeof setInterval>;

        if (visible && stream && videoRef.current && !loadingModels && !isSuccess) {
            interval = setInterval(async () => {
                if (detecting || !videoRef.current) return;

                setDetecting(true);
                try {
                    // 1. Detect Face
                    const detection = await detectFace(videoRef.current);

                    if (!detection) {
                        // Face lost, reset liveness
                        if (!livenessPassed) {
                            holdStartTimeRef.current = null;
                            setProgress(0);
                            setInstruction('Không tìm thấy khuôn mặt. Hãy nhìn thẳng vào camera.');
                        }
                        setDetecting(false);
                        return;
                    }

                    // 2. Liveness Check (Motion) - Only if not yet passed
                    if (!livenessPassed) {
                        setInstruction('Hãy CỬ ĐỘNG TAY / VẪY TAY để xác minh');
                        let motionScore = 0;
                        if (motionDetectorRef.current) {
                            motionScore = motionDetectorRef.current.checkMotion(videoRef.current);
                        }

                        // Threshold > 0.02 means movement
                        if (motionScore > 0.02) {
                            if (holdStartTimeRef.current === null) {
                                holdStartTimeRef.current = Date.now();
                            }

                            const elapsed = Date.now() - holdStartTimeRef.current;
                            const REQUIRED_DURATION = 1500; // 1.5s
                            const percent = Math.min((elapsed / REQUIRED_DURATION) * 100, 100);
                            setProgress(percent);

                            if (elapsed >= REQUIRED_DURATION) {
                                setLivenessPassed(true);
                                setProgress(100);
                                setInstruction('Đã xác minh người thật! Đang đăng nhập...');
                                messageApi.success('Đã xác minh người thật!');
                            }
                        } else {
                            // Still: reset if they stop moving before completion? 
                            // Or maybe just let them pause. Stricter: reset.
                            // Let's reset to ensure continuous motion.
                            holdStartTimeRef.current = null;
                            setProgress(0);
                        }

                        setDetecting(false);
                        return;
                    }

                    // 3. Face Login (Only if Liveness Passed)
                    const descriptorStr = descriptorToString(detection.descriptor);
                    const user = await chatApi.loginWithFace(descriptorStr);

                    // Success!
                    messageApi.success(`Welcome back, ${user.fullName}!`);
                    setIsSuccess(true);
                    onSuccess(user);
                    stopCamera();

                } catch (error) {
                    // Login fail is common while scanning, silent it or log debug
                    // console.debug('Login check failed or face not recognized yet');
                    if (livenessPassed) {
                        setInstruction('Không nhận diện được khuôn mặt. Đang thử lại...');
                    }
                } finally {
                    setDetecting(false);
                }
            }, 500); // Check every 500ms
        }

        return () => {
            if (interval) clearInterval(interval);
        }
    }, [visible, stream, loadingModels, isSuccess, detecting, livenessPassed]);

    return (
        <Modal
            title="Đăng nhập bằng FaceID"
            open={visible}
            onCancel={onClose}
            footer={null}
            width={500}
            destroyOnHidden
        >
            {contextHolder}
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
                            style={{ objectFit: 'cover', transform: 'scaleX(-1)' }}
                        />
                        {/* Status Overlay */}
                        <div style={{
                            position: 'absolute',
                            bottom: 0, left: 0, width: '100%',
                            background: 'rgba(0,0,0,0.6)',
                            color: '#fff',
                            padding: '10px',
                            textAlign: 'center',
                            fontSize: '14px'
                        }}>
                            {instruction}
                        </div>

                        {/* Progress Bar for Liveness */}
                        {!livenessPassed && progress > 0 && (
                            <div style={{
                                position: 'absolute',
                                top: 0, left: 0, width: `${progress}%`,
                                height: '5px',
                                background: '#52c41a',
                                transition: 'width 0.2s'
                            }} />
                        )}

                        {/* Success Scan Line */}
                        {livenessPassed && (
                            <div className="scan-line" style={{
                                position: 'absolute', top: 0, left: 0, width: '100%', height: '2px',
                                background: '#1890ff',
                                boxShadow: '0 0 10px #1890ff',
                                animation: 'scan 2s linear infinite',
                            }} />
                        )}
                    </div>
                )}

                <div style={{ textAlign: 'center' }}>
                    <p>Bước 1: Nhìn vào camera</p>
                    <p style={{ fontWeight: 'bold' }}>Bước 2: Giơ tay / Vẫy tay để xác minh người thật</p>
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
