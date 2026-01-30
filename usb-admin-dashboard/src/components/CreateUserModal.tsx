import React, { useRef, useState, useEffect } from 'react';
import { Modal, Form, Input, Button, message, Select, Row, Col, Card, Spin } from 'antd';
import { UserOutlined, LockOutlined, CameraOutlined, IdcardOutlined, ReloadOutlined } from '@ant-design/icons';
import { loadFaceApiModels, detectFace, descriptorToString } from '../utils/faceApiUtils';
import { chatApi } from '../services/chatApi';
import { agentApi, type Agent } from '../services/api';

interface CreateUserModalProps {
    visible: boolean;
    onClose: () => void;
    onSuccess: () => void;
}

const CreateUserModal: React.FC<CreateUserModalProps> = ({ visible, onClose, onSuccess }) => {
    const [form] = Form.useForm();
    const [messageApi, contextHolder] = message.useMessage();
    const videoRef = useRef<HTMLVideoElement>(null);

    const [loadingModels, setLoadingModels] = useState(true);
    const [detecting, setDetecting] = useState(false);
    const [submitting, setSubmitting] = useState(false);
    const [stream, setStream] = useState<MediaStream | null>(null);
    const [faceDescriptor, setFaceDescriptor] = useState<Float32Array | null>(null);
    const [agents, setAgents] = useState<Agent[]>([]);

    useEffect(() => {
        if (visible) {
            loadAgents();
            startCamera();
        } else {
            stopCamera();
            form.resetFields();
        }
    }, [visible]);

    const startCamera = async () => {
        setLoadingModels(true);
        const modelsLoaded = await loadFaceApiModels();
        if (!modelsLoaded) {
            messageApi.error('Failed to load Face Recognition models');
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
        } catch (error: any) {
            console.error('Camera error:', error);
            if (error.name === 'NotAllowedError' || error.name === 'PermissionDeniedError') {
                messageApi.error('Camera permission denied. Please allow access in browser settings.');
            } else {
                messageApi.error('Unable to access camera. Check HTTPS/Localhost.');
            }
        }
    };

    const stopCamera = () => {
        if (stream) {
            stream.getTracks().forEach(track => track.stop());
            setStream(null);
        }
        setFaceDescriptor(null);
    };



    const loadAgents = async () => {
        try {
            const data = await agentApi.getAllAgents();
            setAgents(data);
        } catch (error) {
            console.error('Failed to load agents', error);
            // Don't block UI, just empty list
        }
    };

    const handleCapture = async () => {
        if (!videoRef.current) return;
        setDetecting(true);
        try {
            const detection = await detectFace(videoRef.current);
            if (detection) {
                setFaceDescriptor(detection.descriptor);
                messageApi.success('Face captured successfully!');
            } else {
                messageApi.warning('No face detected. Please try again.');
            }
        } catch (error) {
            console.error('Detection error:', error);
        } finally {
            setDetecting(false);
        }
    };

    const handleCreate = async () => {
        try {
            const values = await form.validateFields();
            setSubmitting(true);

            // 1. Create User
            const registerRes = await chatApi.registerUser(
                values.username,
                values.password,
                values.fullName,
                values.linkedAgentId || undefined,
                values.role
            );

            const userId = registerRes.userId; // Ensure backend returns userId

            // 2. Register Face (if captured)
            if (faceDescriptor && userId) {
                const descriptorStr = descriptorToString(faceDescriptor);
                await chatApi.registerFace(userId, descriptorStr);
            }

            messageApi.success('User account created successfully!');
            onSuccess();
            onClose();

        } catch (error: any) {
            console.error('Creation error:', error);
            const errorMsg = error.response?.data?.error || error.message || 'Failed to create user';
            messageApi.error(errorMsg);
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <Modal
            title="Create New User & FaceID"
            open={visible}
            onCancel={onClose}
            width={900}
            footer={[
                <Button key="cancel" onClick={onClose}>Cancel</Button>,
                <Button
                    key="submit"
                    type="primary"
                    loading={submitting}
                    onClick={handleCreate}
                    disabled={loadingModels}
                >
                    Create User
                </Button>
            ]}
        // destroyOnClose removed to fix useForm warning
        >
            {contextHolder}
            <Row gutter={24}>
                {/* Left: User Info Form */}
                <Col span={10}>
                    <Card title="User Information" size="small" variant="borderless">
                        <Form form={form} layout="vertical">
                            <Form.Item
                                name="username"
                                label="Username"
                                rules={[{ required: true, message: 'Missing username' }]}
                            >
                                <Input prefix={<UserOutlined />} placeholder="e.g. user01" />
                            </Form.Item>

                            <Form.Item
                                name="password"
                                label="Password"
                                rules={[{ required: true, message: 'Missing password' }]}
                            >
                                <Input.Password prefix={<LockOutlined />} placeholder="******" />
                            </Form.Item>

                            <Form.Item
                                name="fullName"
                                label="Full Name"
                                rules={[{ required: true, message: 'Missing full name' }]}
                            >
                                <Input prefix={<IdcardOutlined />} placeholder="e.g. John Doe" />
                            </Form.Item>

                            <Form.Item name="role" label="Role" initialValue="Employee">
                                <Select>
                                    <Select.Option value="Employee">Employee</Select.Option>
                                    <Select.Option value="Manager">Manager</Select.Option>
                                    <Select.Option value="Admin">Admin</Select.Option>
                                </Select>
                            </Form.Item>

                            <Form.Item name="linkedAgentId" label="Link Workstation (Optional)">
                                <Select placeholder="Select a workstation" allowClear>
                                    {agents.map(agent => (
                                        <Select.Option key={agent.agentId} value={agent.agentId}>
                                            {agent.machineName} ({agent.agentId})
                                        </Select.Option>
                                    ))}
                                </Select>
                            </Form.Item>
                        </Form>
                    </Card>
                </Col>

                {/* Right: Camera */}
                <Col span={14}>
                    <Card title="FaceID Registration" size="small" variant="borderless">
                        <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 16 }}>
                            {loadingModels ? (
                                <Spin tip="Loading AI Models..." />
                            ) : (
                                <div style={{
                                    width: '100%',
                                    height: 300,
                                    background: '#000',
                                    borderRadius: 8,
                                    overflow: 'hidden',
                                    position: 'relative'
                                }}>
                                    <video
                                        ref={videoRef}
                                        autoPlay
                                        muted
                                        style={{ width: '100%', height: '100%', objectFit: 'cover' }}
                                    />
                                    {faceDescriptor && (
                                        <div style={{
                                            position: 'absolute',
                                            top: 10, right: 10,
                                            background: '#52c41a', color: 'white',
                                            padding: '4px 8px', borderRadius: 4,
                                            fontWeight: 'bold'
                                        }}>
                                            Face Captured ✓
                                        </div>
                                    )}
                                </div>
                            )}

                            <Button
                                icon={<CameraOutlined />}
                                onClick={handleCapture}
                                loading={detecting}
                                type={faceDescriptor ? 'default' : 'dashed'}
                                disabled={!stream}
                                block
                            >
                                {faceDescriptor ? 'Retake Photo' : 'Capture Face'}
                            </Button>
                        </div>
                    </Card>
                </Col>
            </Row>
        </Modal>
    );
};

export default CreateUserModal;
