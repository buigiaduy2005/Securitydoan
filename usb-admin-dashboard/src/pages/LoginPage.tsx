import React, { useState } from 'react';
import { Form, Input, Button, Card, Typography, message, Space } from 'antd';
import { LockOutlined, UsbOutlined, UserOutlined } from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import { authApi } from '../services/api';

const { Title, Text } = Typography;

const LoginPage: React.FC = () => {
    const [username, setUsername] = useState('');
    const [password, setPassword] = useState('');
    const [loading, setLoading] = useState(false);
    const [messageApi, contextHolder] = message.useMessage();
    const navigate = useNavigate();

    const handleLogin = async () => {
        setLoading(true);

        try {
            const data = await authApi.login(username, password);
            localStorage.setItem('token', data.token);
            localStorage.setItem('username', username); // Store username
            messageApi.success('Đăng nhập thành công');
            navigate('/dashboard');
        } catch (error: any) {
            console.error(error);
            messageApi.error(error.response?.data?.message || 'Đăng nhập thất bại. Vui lòng kiểm tra lại thông tin.');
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
            background: 'linear-gradient(135deg, #1a1a2e 0%, #16213e 50%, #0f3460 100%)',
        }}>
            {contextHolder}
            <Card
                style={{
                    width: 420,
                    borderRadius: 16,
                    boxShadow: '0 20px 60px rgba(0,0,0,0.3)',
                    background: 'rgba(255,255,255,0.05)',
                    backdropFilter: 'blur(10px)',
                    border: '1px solid rgba(255,255,255,0.1)',
                }}
            >
                <Space direction="vertical" size="large" style={{ width: '100%', textAlign: 'center' }}>
                    <div style={{ marginBottom: 16 }}>
                        <UsbOutlined style={{ fontSize: 48, color: '#1890ff' }} />
                        <Title level={2} style={{ margin: '16px 0 8px', color: '#fff' }}>
                            USB Security
                        </Title>
                        <Text style={{ color: 'rgba(255,255,255,0.6)' }}>
                            Admin Dashboard
                        </Text>
                    </div>

                    <Form
                        name="login"
                        onFinish={handleLogin}
                        autoComplete="off"
                        layout="vertical"
                    >
                        <Form.Item
                            name="username"
                            rules={[{ required: true, message: 'Vui lòng nhập username!' }]}
                        >
                            <Input
                                prefix={<UserOutlined style={{ color: 'rgba(255,255,255,0.5)' }} />}
                                placeholder="Username"
                                size="large"
                                value={username}
                                onChange={(e) => setUsername(e.target.value)}
                                style={{
                                    background: 'rgba(255,255,255,0.1)',
                                    border: '1px solid rgba(255,255,255,0.2)',
                                    borderRadius: 8,
                                    color: 'white'
                                }}
                            />
                        </Form.Item>

                        <Form.Item
                            name="password"
                            rules={[{ required: true, message: 'Vui lòng nhập password!' }]}
                        >
                            <Input.Password
                                prefix={<LockOutlined style={{ color: 'rgba(255,255,255,0.5)' }} />}
                                placeholder="Password"
                                size="large"
                                value={password}
                                onChange={(e) => setPassword(e.target.value)}
                                style={{
                                    background: 'rgba(255,255,255,0.1)',
                                    border: '1px solid rgba(255,255,255,0.2)',
                                    borderRadius: 8,
                                }}
                            />
                        </Form.Item>

                        <Form.Item>
                            <Button
                                type="primary"
                                htmlType="submit"
                                loading={loading}
                                block
                                size="large"
                                style={{
                                    height: 48,
                                    borderRadius: 8,
                                    fontWeight: 600,
                                    background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)',
                                    border: 'none',
                                }}
                            >
                                Đăng nhập
                            </Button>
                        </Form.Item>
                    </Form>

                    <Text style={{ color: 'rgba(255,255,255,0.4)', fontSize: 12 }}>
                        Default Password: Admin@123
                    </Text>
                </Space>
            </Card>
        </div>
    );
};

export default LoginPage;
