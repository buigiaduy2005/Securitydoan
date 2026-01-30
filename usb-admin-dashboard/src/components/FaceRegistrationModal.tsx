import React, { useRef, useState, useEffect } from 'react';
import { Modal, Button, message, Spin, Space } from 'antd';
import { CameraOutlined, SaveOutlined, ReloadOutlined } from '@ant-design/icons';
// import * as faceapi from 'face-api.js';
import { loadFaceApiModels, detectFace, descriptorToString, createMotionDetector } from '../utils/faceApiUtils';
import { chatApi } from '../services/chatApi';

// Text translation map
const CHALLENGE_TEXT = {
    'Motion': 'Giơ tay / Vẫy tay để xác minh'
};

type ChallengeType = 'Motion';
// Specific sequence as requested: Just 1 step
const CHALLENGE_SEQUENCE: ChallengeType[] = ['Motion'];

interface FaceRegistrationModalProps {
    visible: boolean;
    onClose: () => void;
    userId: string;
    username: string;
}

const FaceRegistrationModal: React.FC<FaceRegistrationModalProps> = ({ visible, onClose, userId, username }) => {
    const [messageApi, contextHolder] = message.useMessage();
    const videoRef = useRef<HTMLVideoElement>(null);
    const canvasRef = useRef<HTMLCanvasElement>(null);
    const [loadingModels, setLoadingModels] = useState(true);
    const [detecting, setDetecting] = useState(false);
    const [faceDescriptor, setFaceDescriptor] = useState<Float32Array | null>(null);
    const [stream, setStream] = useState<MediaStream | null>(null);

    // Liveness State
    const [livenessStep, setLivenessStep] = useState(0); // 0: Idle, 1: Challenge, 2: Verified (Done)
    const [currentChallengeIndex, setCurrentChallengeIndex] = useState(0);
    const [verificationMessage, setVerificationMessage] = useState('Giữ khuôn mặt ở giữa camera');
    const [progress, setProgress] = useState(0); // 0 to 100%
    const [detectionInterval, setDetectionInterval] = useState<number | null>(null);

    // Motion detector ref
    const motionDetectorRef = useRef<any>(null);

    // Refs for holding duration state (avoids stale closures in interval)
    const holdStartTimeRef = useRef<number | null>(null);


    useEffect(() => {
        if (visible) {
            setLivenessStep(0);
            setVerificationMessage('Giữ khuôn mặt ở giữa camera để bắt đầu');
            startCamera();
        } else {
            stopCamera();
            if (detectionInterval) clearInterval(detectionInterval);
        }
    }, [visible]);

    // Fix: Ensure video element gets the stream when it mounts
    useEffect(() => {
        if (stream && videoRef.current) {
            videoRef.current.srcObject = stream;
        }
    }, [stream, videoRef.current]);

    const startLivenessCheck = () => {
        // Initialize motion detector
        motionDetectorRef.current = createMotionDetector();

        setLivenessStep(1);
        setCurrentChallengeIndex(0);
        updateChallengeMessage(0);
        holdStartTimeRef.current = null;
        setProgress(0);
    };

    const updateChallengeMessage = (index: number) => {
        const challenge = CHALLENGE_SEQUENCE[index];
        setVerificationMessage(CHALLENGE_TEXT[challenge]);
    };

    const startCamera = async () => {
        setLoadingModels(true);
        const modelsLoaded = await loadFaceApiModels();
        if (!modelsLoaded) {
            messageApi.error('Không tải được AI Models');
            setLoadingModels(false);
            return;
        }
        setLoadingModels(false);

        try {
            if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
                throw new Error("Browser does not support getUserMedia or context is insecure");
            }
            const mediaStream = await navigator.mediaDevices.getUserMedia({ video: true });
            setStream(mediaStream);
            // srcObject assignment moved to useEffect
        } catch (error: any) {
            console.error('Camera error:', error);
            if (error.name === 'NotAllowedError' || error.name === 'PermissionDeniedError') {
                messageApi.error('Quyền truy cập Camera bị từ chối. Vui lòng cấp quyền trong cài đặt trình duyệt (biểu tượng ổ khóa/cảnh báo trên thanh địa chỉ).');
            } else {
                messageApi.error('Không thể truy cập Camera. Hãy đảm bảo bạn truy cập qua HTTPS hoặc Localhost.');
            }
        }
    };

    const stopCamera = () => {
        if (stream) {
            stream.getTracks().forEach(track => track.stop());
            setStream(null);
        }
        setFaceDescriptor(null);
        if (detectionInterval) {
            window.clearInterval(detectionInterval);
            setDetectionInterval(null);
        }
    };

    // Continuous Detection Loop for Liveness
    useEffect(() => {
        if (!stream || !videoRef.current || livenessStep === 0 || livenessStep === 2) return;

        const interval = window.setInterval(async () => {
            if (!videoRef.current) return;

            const detection = await detectFace(videoRef.current);
            if (!detection) {
                holdStartTimeRef.current = null;
                setProgress(0);
                return;
            }

            // Check motion
            let challengePassed = false;
            let motionScore = 0;

            if (motionDetectorRef.current) {
                motionScore = motionDetectorRef.current.checkMotion(videoRef.current);
                // Threshold: Experimentally, waving hand creates > 0.05 score easily
                if (motionScore > 0.02) {
                    challengePassed = true;
                }
            }

            if (challengePassed) {
                if (holdStartTimeRef.current === null) {
                    holdStartTimeRef.current = Date.now();
                }

                const elapsed = Date.now() - holdStartTimeRef.current;
                // Require shorter duration for hand wave (e.g. 1.5s is enough to prove liveness)
                const REQUIRED_DURATION = 1500;
                const percent = Math.min((elapsed / REQUIRED_DURATION) * 100, 100);
                setProgress(percent);

                if (elapsed >= REQUIRED_DURATION) {
                    // Challenge Complete
                    holdStartTimeRef.current = null;
                    setProgress(0);

                    // Done
                    setLivenessStep(2); // 2 is Verified
                    setVerificationMessage('Xác thực thành công! Bạn có thể chụp ảnh ngay.');
                    messageApi.success('Xác thực người thật thành công!');
                }
            } else {
                // Reset if no motion
                holdStartTimeRef.current = null;
                setProgress(0);
            }

        }, 200); // Check faster (200ms) for motion to catch waves

        setDetectionInterval(interval);
        return () => clearInterval(interval);

    }, [stream, livenessStep]);

    const handleCapture = async () => {
        console.log('Capture clicked');
        if (!videoRef.current) {
            console.error('Video ref is null');
            return;
        }

        setDetecting(true);
        try {
            const detection = await detectFace(videoRef.current);
            if (detection) {
                setFaceDescriptor(detection.descriptor);
                messageApi.success('Face detected successfully!');

                // Draw face on canvas (optional feedback)
                // const dims = faceapi.matchDimensions(canvasRef.current!, videoRef.current, true);
                // faceapi.draw.drawDetections(canvasRef.current!, faceapi.resizeResults(detection, dims));
            } else {
                messageApi.warning('No face detected. Please try again.');
            }
        } catch (error) {
            console.error('Detection error:', error);
            messageApi.error('Error detecting face');
        } finally {
            setDetecting(false);
        }
    };

    const handleSave = async () => {
        if (!faceDescriptor) return;

        try {
            const descriptorStr = descriptorToString(faceDescriptor);
            await chatApi.registerFace(userId, descriptorStr);
            messageApi.success(`FaceID registered for ${username}`);
            onClose();
        } catch (error) {
            console.error('Save error:', error);
            messageApi.error('Failed to save FaceID');
        }
    };

    return (
        <Modal
            title={`Đăng ký FaceID cho ${username}`}
            open={visible}
            onCancel={onClose}
            footer={[
                <Button key="close" onClick={onClose}>Đóng</Button>
            ]}
            width={600}
            destroyOnHidden
        >
            {contextHolder}
            <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 16 }}>
                {loadingModels ? (
                    <div style={{ height: 360, display: 'flex', justifyContent: 'center', alignItems: 'center' }}>
                        <Spin tip="Loading AI Models..." size="large"><div style={{ width: 100 }} /></Spin>
                    </div>
                ) : (
                    <div style={{
                        position: 'relative',
                        width: 480,
                        height: 360,
                        background: '#000',
                        borderRadius: 8,
                        overflow: 'hidden',
                        display: 'flex',
                        justifyContent: 'center',
                        alignItems: 'center'
                    }}>
                        {stream ? (
                            <>
                                <video
                                    ref={videoRef}
                                    autoPlay
                                    muted
                                    width={480}
                                    height={360}
                                    style={{ objectFit: 'cover', transform: 'scaleX(-1)' }}
                                />
                                <canvas ref={canvasRef} style={{ position: 'absolute', top: 0, left: 0, pointerEvents: 'none' }} />
                            </>
                        ) : (
                            <div style={{ textAlign: 'center', color: '#fff', padding: 20 }}>
                                <p style={{ color: '#ff4d4f', fontSize: 24 }}><CameraOutlined /></p>
                                <p>Không thể truy cập Camera. Kiểm tra kết nối (HTTPS/Localhost) hoặc quyền truy cập.</p>
                                <Button
                                    size="small"
                                    onClick={startCamera}
                                    icon={<ReloadOutlined />}
                                    danger
                                >
                                    Thử lại
                                </Button>
                            </div>
                        )}
                        {!stream && !loadingModels && <div style={{ position: 'absolute', top: 0, left: 0, width: '100%', height: '100%', zIndex: -1 }} />}
                    </div>
                )}

                <div style={{ width: '100%', padding: '0 20px' }}>
                    <p style={{ textAlign: 'center', fontSize: 16, fontWeight: 'bold' }}>{verificationMessage}</p>
                    {livenessStep > 0 && livenessStep < 2 && (
                        <div style={{ width: '100%', background: '#eee', height: 10, borderRadius: 5, marginTop: 5 }}>
                            <div style={{
                                width: `${progress}%`,
                                background: '#52c41a',
                                height: '100%',
                                borderRadius: 5,
                                transition: 'width 0.2s'
                            }} />
                        </div>
                    )}
                    {livenessStep === 2 && <p style={{ color: 'green', fontWeight: 'bold', textAlign: 'center' }}>✓ Đã xác minh người thật</p>}
                </div>

                <Space size="large">
                    {livenessStep < 2 ? (
                        <Button
                            type="primary"
                            onClick={startLivenessCheck}
                            disabled={!stream || livenessStep > 0}
                            loading={livenessStep > 0}
                        >
                            {livenessStep === 0 ? 'Bắt đầu Xác thực' : `Đang xử lý ${Math.round(progress)}%...`}
                        </Button>
                    ) : (
                        !faceDescriptor ? (
                            <Button
                                type="primary"
                                icon={<CameraOutlined />}
                                onClick={handleCapture}
                                loading={detecting}
                                size="large"
                            >
                                Chụp khuôn mặt
                            </Button>
                        ) : (
                            <>
                                <Button
                                    icon={<ReloadOutlined />}
                                    onClick={() => setFaceDescriptor(null)}
                                >
                                    Chụp lại
                                </Button>
                                <Button
                                    type="primary"
                                    icon={<SaveOutlined />}
                                    onClick={handleSave}
                                    style={{ background: '#52c41a', borderColor: '#52c41a' }}
                                    size="large"
                                >
                                    Lưu FaceID
                                </Button>
                            </>
                        )
                    )}
                </Space>
            </div>
        </Modal>
    );
};

export default FaceRegistrationModal;
