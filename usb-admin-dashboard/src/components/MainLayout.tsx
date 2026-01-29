import React from 'react';
// Force Rebuild
import { Outlet, useNavigate, useLocation } from 'react-router-dom';
import { Layout, Menu, Avatar, Dropdown, Space, Badge } from 'antd';
import {
    DashboardOutlined,
    SafetyCertificateOutlined,
    DesktopOutlined,
    HistoryOutlined,
    TeamOutlined,
    UserOutlined,
    LogoutOutlined,
    BellOutlined,
    MessageOutlined,
    VideoCameraOutlined
} from '@ant-design/icons';
import { message } from 'antd';
import { useState, useEffect } from 'react';
import VideoCallModal from './VideoCallModal';
import signalRService from '../services/signalr';

const { Header, Sider, Content } = Layout;

const MainLayout: React.FC = () => {

    const navigate = useNavigate();
    const location = useLocation();
    const username = localStorage.getItem('username') || 'Admin';

    // Global Video Call State
    const [videoModalVisible, setVideoModalVisible] = useState(false);
    const [incomingCallData, setIncomingCallData] = useState<{ callerId: string, callerName: string, offer: any } | undefined>(undefined);
    const [isIncomingCall, setIsIncomingCall] = useState(false);

    useEffect(() => {
        // Connect SignalR if not connected (handled by pages usually, but good to ensure)

        // Listener for Global Incoming Calls
        const onCallReceived = (data: any) => {
            console.log('Global Layout: Incoming call received:', data);
            setIncomingCallData(data);
            setIsIncomingCall(true);
            setVideoModalVisible(true);
            message.info(`Incoming call from ${data.callerName}`);
        };

        signalRService.onCallReceived(onCallReceived);

        // Cleanup? SignalR service manages event listeners array, but we should be careful not to duplicate.
        // Assuming signalRService handles single listener or we just add it once on mount.

        return () => {
            // Ideally remove listener
        };
    }, []);

    const handleLogout = () => {
        localStorage.removeItem('token');
        localStorage.removeItem('username');
        navigate('/login');
    };

    const menuItems = [
        {
            key: '/dashboard',
            icon: <DashboardOutlined />,
            label: 'Dashboard'
        },
        {
            key: '/dashboard/whitelist',
            icon: <SafetyCertificateOutlined />,
            label: 'Whitelist'
        },
        {
            key: '/dashboard/agents',
            icon: <DesktopOutlined />,
            label: 'Agents'
        },
        {
            key: '/dashboard/groups',
            icon: <TeamOutlined />,
            label: 'Groups'
        },
        {
            key: '/dashboard/users',
            icon: <UserOutlined />,
            label: 'Users'
        },
        {
            key: '/dashboard/logs',
            icon: <HistoryOutlined />,
            label: 'Logs'
        },
        {
            key: '/chat',
            icon: <MessageOutlined />,
            label: 'Chat',
            onClick: () => window.location.href = '/chat'
        }
    ];

    const userMenuItems = [
        {
            key: 'profile',
            icon: <UserOutlined />,
            label: 'Profile'
        },
        {
            type: 'divider' as const
        },
        {
            key: 'logout',
            icon: <LogoutOutlined />,
            label: 'Đăng xuất',
            onClick: handleLogout
        }
    ];

    return (
        <Layout style={{ minHeight: '100vh' }}>
            <Sider
                width={220}
                style={{
                    background: '#141414',
                    borderRight: '1px solid #303030'
                }}
            >
                <div style={{
                    height: 64,
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    borderBottom: '1px solid #303030',
                    marginBottom: 8
                }}>
                    <SafetyCertificateOutlined style={{ fontSize: 28, color: '#1890ff', marginRight: 8 }} />
                    <span style={{ fontSize: 16, fontWeight: 'bold', color: '#fff' }}>
                        USB Security
                    </span>
                </div>

                <Menu
                    theme="dark"
                    mode="inline"
                    selectedKeys={[location.pathname]}
                    items={menuItems}
                    onClick={({ key }) => navigate(key)}
                    style={{ background: 'transparent', border: 'none' }}
                />
            </Sider>

            <Layout>
                <Header style={{
                    background: '#141414',
                    padding: '0 24px',
                    display: 'flex',
                    justifyContent: 'space-between',
                    alignItems: 'center',
                    borderBottom: '1px solid #303030'
                }}>
                    <h1 style={{ margin: 0, fontSize: 20, color: '#fff' }}>
                        USB Blocking Admin
                    </h1>

                    <Space size="large">
                        <Badge count={0} showZero={false}>
                            <BellOutlined style={{ fontSize: 20, color: '#fff', cursor: 'pointer' }} />
                        </Badge>

                        <Dropdown menu={{ items: userMenuItems }} placement="bottomRight">
                            <Space style={{ cursor: 'pointer', color: '#fff' }}>
                                <Avatar icon={<UserOutlined />} />
                                <span>{username}</span>
                            </Space>
                        </Dropdown>
                    </Space>
                </Header>

                <Content style={{
                    margin: 24,
                    padding: 24,
                    background: '#1f1f1f',
                    borderRadius: 8,
                    minHeight: 280,
                    overflow: 'auto'
                }}>
                    <Outlet />
                </Content>
            </Layout>

            {/* Global Video Call Modal */}
            <VideoCallModal
                visible={videoModalVisible}
                onClose={() => setVideoModalVisible(false)}
                isIncomingCall={isIncomingCall}
                incomingCallerId={incomingCallData?.callerId}
                incomingCallerName={incomingCallData?.callerName}
                incomingOffer={incomingCallData?.offer}
            />
        </Layout >
    );
};

export default MainLayout;
