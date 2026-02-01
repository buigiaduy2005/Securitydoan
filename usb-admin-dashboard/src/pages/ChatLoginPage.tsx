import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Card, Form, Input, Button, Typography, Space, message } from 'antd';
import { UserOutlined, LockOutlined, SafetyCertificateOutlined, ScanOutlined } from '@ant-design/icons';
import { chatApi } from '../services/chatApi';
import FaceLoginModal from '../components/FaceLoginModal';

const { Title, Text } = Typography;

interface LoginFormValues {
    username: string;
    password: string;
}

const ChatLoginPage: React.FC = () => {
    const [messageApi, contextHolder] = message.useMessage();
    const [loading, setLoading] = useState(false);
    const [faceModalVisible, setFaceModalVisible] = useState(false);
    const navigate = useNavigate();

    const handleFaceLoginSuccess = (user: any) => {
        // Store user info in localStorage
        localStorage.setItem('chatUser', JSON.stringify(user));
        localStorage.setItem('chatUserId', user.userId);
        localStorage.setItem('chatUsername', user.username);
        localStorage.setItem('chatUserRole', user.role);
        if (user.token) {
            localStorage.setItem('token', user.token);
        }

        messageApi.success({
            content: `✅ Đăng nhập thành công bằng FaceID! Chào mừng ${user.fullName} (${user.role})`,
            duration: 3,
        });

        setFaceModalVisible(false);
        setTimeout(() => {
            navigate('/chat');
        }, 500);
    };

    const handleLogin = async (values: LoginFormValues) => {
        setLoading(true);
        try {
            const response = await chatApi.authenticateUser(values.username, values.password);

            // Store user info in localStorage
            // Store user info in localStorage
            localStorage.setItem('chatUser', JSON.stringify(response));
            localStorage.setItem('chatUserId', response.userId);
            localStorage.setItem('chatUsername', response.username);
            localStorage.setItem('chatUserRole', response.role);
            if (response.token) {
                localStorage.setItem('token', response.token);
                localStorage.setItem('chatToken', response.token);
            }

            messageApi.success({
                content: `✅ Đăng nhập thành công! Chào mừng ${response.fullName} (${response.role})`,
                duration: 3,
            });

            // Small delay to show success message
            setTimeout(() => {
                navigate('/chat');
            }, 500);
        } catch (error: any) {
            console.error('Login error:', error);

            // Better error messages
            let errorMessage = 'Đăng nhập thất bại!';
            if (error.response?.status === 401) {
                errorMessage = '❌ Sai tên đăng nhập hoặc mật khẩu!';
            } else if (error.response?.data?.error) {
                errorMessage = `❌ ${error.response.data.error}`;
            } else if (error.message) {
                errorMessage = `❌ Lỗi: ${error.message}`;
            }

            messageApi.error({
                content: errorMessage,
                duration: 4,
            });
        } finally {
            setLoading(false);
        }
    };

    return (
        <div style={{
            minHeight: '100vh',
            display: 'flex',
            justifyContent: 'center',
            alignItems: 'center',
            background: 'linear-gradient(135deg, #0f0f23 0%, #1a1a2e 50%, #16213e 100%)',
        }}>
            <Card
                style={{
                    width: 450,
                    background: 'rgba(26, 26, 46, 0.9)',
                    border: '1px solid rgba(255, 255, 255, 0.1)',
                    boxShadow: '0 8px 32px rgba(0, 0, 0, 0.5)',
                }}
            >
                {contextHolder}
                <Space direction="vertical" size={24} style={{ width: '100%', textAlign: 'center' }}>
                    {/* Logo & Title */}
                    <div>
                        <SafetyCertificateOutlined style={{ fontSize: 64, color: '#1890ff', marginBottom: 16 }} />
                        <Title level={2} style={{ margin: 0, color: '#fff' }}>
                            InsiderChat
                        </Title>
                        <Text type="secondary">Hệ thống Chat Nội Bộ An Toàn</Text>
                    </div>

                    {/* Login Form */}
                    <Form
                        name="chat-login"
                        onFinish={handleLogin}
                        autoComplete="off"
                        size="large"
                    >
                        <Form.Item
                            name="username"
                            rules={[{ required: true, message: 'Vui lòng nhập tên đăng nhập!' }]}
                        >
                            <Input
                                prefix={<UserOutlined />}
                                placeholder="Tên đăng nhập"
                                autoComplete="username"
                            />
                        </Form.Item>

                        <Form.Item
                            name="password"
                            rules={[{ required: true, message: 'Vui lòng nhập mật khẩu!' }]}
                        >
                            <Input.Password
                                prefix={<LockOutlined />}
                                placeholder="Mật khẩu"
                                autoComplete="current-password"
                            />
                        </Form.Item>

                        <Form.Item>
                            <Button type="primary" htmlType="submit" block loading={loading}>
                                Đăng nhập
                            </Button>
                            <Button
                                icon={<ScanOutlined />}
                                block
                                size="large"
                                style={{ marginTop: 12, background: 'linear-gradient(90deg, #13c2c2 0%, #08979c 100%)', color: 'white', borderColor: 'transparent' }}
                                onClick={() => setFaceModalVisible(true)}
                            >
                                Đăng nhập bằng FaceID
                            </Button>
                        </Form.Item>

                        {/* Info */}
                        <div style={{ textAlign: 'left', marginTop: 24 }}>
                            <Text type="secondary" style={{ fontSize: 12 }}>
                                💡 <strong>Lưu ý Bảo mật:</strong>
                                <br />
                                • Chỉ đăng nhập từ máy tính đã đăng ký
                                <br />
                                • Hệ thống kiểm tra trạng thái máy trạm
                                <br />
                                • Tài khoản được phân quyền theo vai trò
                            </Text>
                        </div>

                        {/* Demo Accounts */}
                        <div style={{
                            marginTop: 16,
                            padding: 12,
                            background: 'rgba(24, 144, 255, 0.1)',
                            borderRadius: 4,
                            textAlign: 'left'
                        }}>
                            <Text type="secondary" style={{ fontSize: 11 }}>
                                📝 <strong>Tài khoản mẫu (nếu có):</strong>
                                <br />
                                <code style={{ color: '#1890ff' }}>admin / admin123</code> (Admin)
                                <br />
                                <code style={{ color: '#52c41a' }}>employee / emp123</code> (Nhân viên)
                            </Text>
                        </div>
                    </Form>

                    <FaceLoginModal
                        visible={faceModalVisible}
                        onClose={() => setFaceModalVisible(false)}
                        onSuccess={handleFaceLoginSuccess}
                    />
                </Space>
            </Card>
        </div>
    );
};

export default ChatLoginPage;
