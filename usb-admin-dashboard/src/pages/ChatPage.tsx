import React, { useState, useEffect, useRef } from 'react';
import {
    Layout,
    Card,
    List,
    Input,
    Button,
    Typography,
    Space,
    Badge,
    Avatar,
    message,
    Tag,
    Modal,
    Descriptions,
} from 'antd';
import {
    SendOutlined,
    UserOutlined,
    DesktopOutlined,
    SafetyCertificateOutlined,
    VideoCameraAddOutlined,
    VideoCameraOutlined,
    LogoutOutlined,
    CloseOutlined,
    IdcardOutlined,
} from '@ant-design/icons';
import { chatApi, type ChatUser, type ChatMessage } from '../services/chatApi';
import VideoCallModal from '../components/VideoCallModal';
import signalRService from '../services/signalr';
import Feed from '../components/Feed';

const { Header, Sider, Content } = Layout;
const { Title, Text } = Typography;
const { TextArea } = Input;

const ChatPage: React.FC = () => {
    const [users, setUsers] = useState<ChatUser[]>([]);
    const [selectedUser, setSelectedUser] = useState<ChatUser | null>(null);
    const [messages, setMessages] = useState<ChatMessage[]>([]);
    const [inputMessage, setInputMessage] = useState('');
    const [currentUserId, setCurrentUserId] = useState<string | null>(null);
    const [loading, setLoading] = useState(false);

    // Profile Modal State
    const [profileModalVisible, setProfileModalVisible] = useState(false);

    const messagesEndRef = useRef<HTMLDivElement>(null);

    // Load users on mount
    useEffect(() => {
        loadUsers();
        // Get current user from localStorage (set by ChatLoginPage)
        const userId = localStorage.getItem('chatUserId');
        if (userId) {
            setCurrentUserId(userId);
        }
    }, []);

    const loadUsers = async () => {
        try {
            const usersData = await chatApi.getAllUsers();
            console.log('Loaded users:', usersData);
            setUsers(usersData);
        } catch (error: any) {
            console.error('Failed to load users:', error);
            console.error('Error response:', error.response);
            message.error(`Failed to load users: ${error.response?.data?.error || error.message || 'Unknown error'}`);
        }
    };

    const scrollToBottom = () => {
        messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
    };

    // Video Call State
    const [videoModalVisible, setVideoModalVisible] = useState(false);
    const [incomingCallData, setIncomingCallData] = useState<{ callerId: string, callerName: string, offer: any } | undefined>(undefined);
    const [isIncomingCall, setIsIncomingCall] = useState(false);

    useEffect(() => {
        // Prepare SignalR for calls
        if (!signalRService.isConnected()) {
            signalRService.connect().catch(console.error);
        }

        const onCallReceived = (data: any) => {
            console.log('Chat Page: Incoming call received:', data);
            setIncomingCallData(data);
            setIsIncomingCall(true);
            setVideoModalVisible(true);
            message.info(`Incoming call from ${data.callerName}`);
        };

        signalRService.onCallReceived(onCallReceived);

        return () => {
            // cleanup if needed
        };
    }, []);

    const [currentConversationId, setCurrentConversationId] = useState<string | null>(null);

    useEffect(() => {
        scrollToBottom();
    }, [messages]);

    const handleUserSelect = async (user: ChatUser) => {
        if (!currentUserId) return;

        setSelectedUser(user);
        setMessages([]); // Clear previous messages
        setLoading(true);

        try {
            // 1. Get all conversations for current user
            const conversations = await chatApi.getUserConversations(currentUserId);

            // 2. Find conversation with selected user (Direct type)
            let conversation = conversations.find(c =>
                c.type === 'Direct' && c.participants.includes(user.id)
            );

            // 3. If not found, create new conversation
            if (!conversation) {
                console.log('Creating new conversation with:', user.username);
                conversation = await chatApi.createConversation([currentUserId, user.id], 'Direct');
            }

            if (conversation) {
                setCurrentConversationId(conversation.id);
                // 4. Load messages
                const history = await chatApi.getConversationMessages(conversation.id);
                setMessages(history.reverse()); // Show newest at bottom
            }

        } catch (error) {
            console.error('Error selecting user:', error);
            message.error('Failed to load conversation');
        } finally {
            setLoading(false);
        }
    };

    const handleSendMessage = async () => {
        if (!inputMessage.trim() || !currentConversationId || !currentUserId) return;

        setLoading(true);
        try {
            const msg = await chatApi.sendMessage(currentUserId, currentConversationId, inputMessage);
            setMessages([...messages, msg]);
            setInputMessage('');
        } catch (error: any) {
            message.error(error.response?.data?.error || 'Failed to send message');
        } finally {
            setLoading(false);
        }
    };

    // Derived current user
    const currentUser = users.find(u => u.id === currentUserId);

    return (
        <Layout style={{ minHeight: '100vh', background: '#0f0f23' }}>
            <Header style={{
                background: 'linear-gradient(90deg, #1a1a2e 0%, #16213e 100%)',
                padding: '0 24px',
                borderBottom: '1px solid rgba(255,255,255,0.1)',
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
            }}>
                <Space>
                    <SafetyCertificateOutlined style={{ fontSize: 28, color: '#1890ff' }} />
                    <Title level={4} style={{ margin: 0, color: '#fff' }}>
                        InsiderChat
                    </Title>
                </Space>

                {/* Profile Button */}
                <Space style={{ cursor: 'pointer' }} onClick={() => setProfileModalVisible(true)}>
                    <Text strong style={{ color: '#fff', marginRight: 8 }}>
                        {currentUser?.fullName || 'User'}
                    </Text>
                    <Avatar
                        icon={<UserOutlined />}
                        style={{ backgroundColor: '#1890ff' }}
                    />
                </Space>
            </Header>

            <Layout>
                {/* LEFT SIDER: Navigation & Functions */}
                <Sider width={280} style={{ background: '#161623', borderRight: '1px solid #2a2a2a', height: 'calc(100vh - 64px)', overflowY: 'auto' }}>
                    <div style={{ padding: 16 }}>
                        <Button
                            type="text"
                            block
                            style={{ color: !selectedUser ? '#1890ff' : '#fff', textAlign: 'left', marginBottom: 4, height: 48, fontSize: 16, background: !selectedUser ? 'rgba(24, 144, 255, 0.1)' : 'transparent' }}
                            icon={<DesktopOutlined />}
                            onClick={() => setSelectedUser(null)}
                        >
                            News Feed
                        </Button>
                        <Button
                            type="text"
                            block
                            style={{ color: '#fff', textAlign: 'left', marginBottom: 4, height: 48, fontSize: 16 }}
                            icon={<VideoCameraAddOutlined />}
                            onClick={async () => {
                                try {
                                    const userId = localStorage.getItem('chatUserId');
                                    if (!userId) return message.error('Not logged in');
                                    const room = await chatApi.createRoom(userId);
                                    message.success(`Created Room: ${room.code}`);
                                    window.location.href = `/chat/meeting/${room.code}`;
                                } catch (error) {
                                    message.error('Failed to create room');
                                }
                            }}
                        >
                            Create Meeting
                        </Button>
                        <Button
                            type="text"
                            block
                            style={{ color: '#fff', textAlign: 'left', marginBottom: 4, height: 48, fontSize: 16 }}
                            icon={<VideoCameraOutlined />}
                            onClick={() => {
                                const code = prompt('Enter Room Code:');
                                if (code) window.location.href = `/chat/meeting/${code}`;
                            }}
                        >
                            Join Meeting
                        </Button>

                        <Button
                            type="text"
                            block
                            style={{ color: '#fff', textAlign: 'left', marginBottom: 4, height: 48, fontSize: 16 }}
                            icon={<IdcardOutlined />}
                            onClick={() => setProfileModalVisible(true)}
                        >
                            My Profile
                        </Button>

                        <div style={{ height: 1, background: '#2a2a2a', margin: '16px 0' }} />

                        {localStorage.getItem('chatUserRole') === 'Admin' && (
                            <Button
                                type="text"
                                block
                                style={{ color: '#52c41a', textAlign: 'left', marginBottom: 4, height: 48, fontSize: 16 }}
                                icon={<SafetyCertificateOutlined />}
                                onClick={() => window.location.href = '/login'}
                            >
                                Admin Dashboard
                            </Button>
                        )}

                        <Button
                            type="text"
                            block
                            danger
                            style={{ textAlign: 'left', marginBottom: 4, height: 48, fontSize: 16 }}
                            icon={<LogoutOutlined />}
                            onClick={() => {
                                localStorage.clear();
                                window.location.href = `/chat/login`;
                            }}
                        >
                            Logout
                        </Button>
                    </div>
                </Sider>

                {/* CENTER CONTENT: Always Feed */}
                <Content style={{ background: '#0f0f15', padding: 0, position: 'relative' }}>
                    <Feed />

                    {/* FLOATING CHAT WINDOW (Facebook Messenger Style) */}
                    {selectedUser && (
                        <div style={{
                            position: 'fixed',
                            bottom: 0,
                            right: 320, // Next to Right Sider (300px) + 20px padding
                            width: 340,
                            height: 480,
                            background: '#242526',
                            borderRadius: '12px 12px 0 0',
                            boxShadow: '0 -2px 10px rgba(0,0,0,0.3)',
                            display: 'flex',
                            flexDirection: 'column',
                            zIndex: 1000,
                            border: '1px solid #333'
                        }}>
                            {/* Chat Header */}
                            <div style={{
                                padding: '8px 12px',
                                borderBottom: '1px solid #333',
                                display: 'flex',
                                justifyContent: 'space-between',
                                alignItems: 'center',
                                background: '#242526',
                                borderRadius: '12px 12px 0 0',
                                cursor: 'pointer'
                            }}
                                onClick={() => {/* Maybe minimize feature later */ }}
                            >
                                <Space>
                                    <Badge dot status={selectedUser.isOnline ? 'success' : 'default'}>
                                        <Avatar icon={<UserOutlined />} size="small" />
                                    </Badge>
                                    <div>
                                        <Text strong style={{ color: '#fff', fontSize: 14 }}>{selectedUser.fullName}</Text>
                                        {selectedUser.linkedAgentId && <Tag color="blue" style={{ fontSize: 9, marginLeft: 4, lineHeight: '12px' }}>Agent</Tag>}
                                    </div>
                                </Space>
                                <Space>
                                    <Button
                                        type="text"
                                        icon={<VideoCameraOutlined />}
                                        size="small"
                                        style={{ color: '#1890ff' }}
                                        onClick={async (e) => {
                                            e.stopPropagation();
                                            // Quick Video Call Logic
                                            try {
                                                const userId = localStorage.getItem('chatUserId');
                                                if (!userId) return;
                                                const room = await chatApi.createRoom(userId);
                                                // Send link to user (TODO: Automated invite)
                                                // For now just redirect
                                                window.location.href = `/chat/meeting/${room.code}`;
                                            } catch (err) { }
                                        }}
                                    />
                                    <Button
                                        type="text"
                                        icon={<CloseOutlined />}
                                        size="small"
                                        style={{ color: '#aaa' }}
                                        onClick={(e) => {
                                            e.stopPropagation();
                                            setSelectedUser(null);
                                        }}
                                    />
                                </Space>
                            </div>

                            {/* Chat Body */}
                            <div style={{ flex: 1, overflowY: 'auto', padding: 12, display: 'flex', flexDirection: 'column' }}>
                                {messages.map((msg) => (
                                    <div key={msg.id} style={{ marginBottom: 8, alignSelf: msg.senderId === currentUserId ? 'flex-end' : 'flex-start', maxWidth: '85%' }}>
                                        <div style={{
                                            padding: '8px 12px',
                                            borderRadius: 18,
                                            background: msg.senderId === currentUserId ? '#0084ff' : '#3e4042',
                                            color: '#fff',
                                            fontSize: 13
                                        }}>
                                            {msg.content}
                                        </div>
                                        <div style={{ fontSize: 10, color: '#aaa', marginTop: 2, textAlign: msg.senderId === currentUserId ? 'right' : 'left', paddingLeft: 4, paddingRight: 4 }}>
                                            {new Date(msg.timestamp).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
                                        </div>
                                    </div>
                                ))}
                                <div ref={messagesEndRef} />
                            </div>

                            {/* Chat Footer */}
                            <div style={{ padding: 12, borderTop: '1px solid #333' }}>
                                <Space.Compact style={{ width: '100%' }}>
                                    <TextArea
                                        value={inputMessage}
                                        onChange={(e) => setInputMessage(e.target.value)}
                                        placeholder="Aa"
                                        autoSize={{ minRows: 1, maxRows: 4 }}
                                        style={{
                                            background: '#3a3b3c',
                                            color: '#fff',
                                            border: 'none',
                                            borderRadius: 20,
                                            resize: 'none',
                                            padding: '8px 12px'
                                        }}
                                        onPressEnter={(e) => {
                                            if (!e.shiftKey) {
                                                e.preventDefault();
                                                handleSendMessage();
                                            }
                                        }}
                                    />
                                    <Button type="text" icon={<SendOutlined />} onClick={handleSendMessage} disabled={loading} style={{ color: '#0084ff', marginLeft: 4 }} />
                                </Space.Compact>
                            </div>
                        </div>
                    )}
                </Content>

                {/* RIGHT SIDER: Online Users */}
                <Sider width={300} style={{ background: '#161623', borderLeft: '1px solid #2a2a2a', height: 'calc(100vh - 64px)' }}>
                    <div style={{ padding: 16, height: '100%', display: 'flex', flexDirection: 'column' }}>
                        <Title level={5} style={{ color: '#aaa', marginBottom: 16 }}>Online Contacts</Title>
                        <div style={{ flex: 1, overflowY: 'auto' }}>
                            <List
                                dataSource={users}
                                renderItem={(user) => (
                                    <div
                                        className="user-item"
                                        style={{
                                            padding: '8px 12px',
                                            marginBottom: 4,
                                            borderRadius: 8,
                                            cursor: 'pointer',
                                            background: selectedUser?.id === user.id ? 'rgba(24, 144, 255, 0.2)' : 'transparent',
                                            transition: 'all 0.2s',
                                            display: 'flex',
                                            alignItems: 'center'
                                        }}
                                        onClick={() => handleUserSelect(user)}
                                        onMouseEnter={(e) => e.currentTarget.style.background = 'rgba(255,255,255,0.05)'}
                                        onMouseLeave={(e) => e.currentTarget.style.background = selectedUser?.id === user.id ? 'rgba(24, 144, 255, 0.2)' : 'transparent'}
                                    >
                                        <Badge dot status={user.isOnline ? 'success' : 'default'} offset={[-4, 24]}>
                                            <Avatar icon={<UserOutlined />} style={{ backgroundColor: user.isOnline ? '#52c41a' : '#555' }} />
                                        </Badge>
                                        <div style={{ marginLeft: 12, flex: 1 }}>
                                            <Text style={{ color: '#fff', display: 'block', fontWeight: 500 }}>{user.fullName}</Text>
                                            {user.linkedAgentId && (
                                                <Tag color="blue" style={{ fontSize: 10, marginTop: 2, border: 'none' }}>Agent</Tag>
                                            )}
                                        </div>
                                    </div>
                                )}
                            />
                        </div>
                    </div>
                </Sider>
            </Layout>

            <VideoCallModal
                visible={videoModalVisible}
                onClose={() => setVideoModalVisible(false)}
                isIncomingCall={isIncomingCall}
                incomingCallerId={incomingCallData?.callerId}
                incomingCallerName={incomingCallData?.callerName}
                incomingOffer={incomingCallData?.offer}
            />

            {/* PROFILE MODAL */}
            <Modal
                title="Hồ Sơ Của Tôi"
                open={profileModalVisible}
                onCancel={() => setProfileModalVisible(false)}
                footer={[
                    <Button key="close" onClick={() => setProfileModalVisible(false)}>
                        Đóng
                    </Button>
                ]}
                centered
            >
                {currentUser ? (
                    <Descriptions column={1} bordered>
                        <Descriptions.Item label="Họ và Tên">{currentUser.fullName}</Descriptions.Item>
                        <Descriptions.Item label="Username">{currentUser.username}</Descriptions.Item>
                        <Descriptions.Item label="Vai trò">
                            <Tag color={currentUser.role === 'Admin' ? 'red' : 'blue'}>{currentUser.role}</Tag>
                        </Descriptions.Item>
                        <Descriptions.Item label="Phòng ban / Máy">
                            {currentUser.linkedAgentId ? (
                                <Tag color="orange">{currentUser.linkedAgentId}</Tag>
                            ) : (
                                <Text type="secondary">Chưa liên kết</Text>
                            )}
                        </Descriptions.Item>
                        <Descriptions.Item label="Face ID">
                            {currentUser.faceDescriptor ? (
                                <Tag color="green">Đã kích hoạt</Tag>
                            ) : (
                                <Tag color="default">Chưa đăng ký</Tag>
                            )}
                        </Descriptions.Item>
                        <Descriptions.Item label="ID Hệ Thống">
                            <Text code copyable>{currentUser.id}</Text>
                        </Descriptions.Item>
                    </Descriptions>
                ) : (
                    <div style={{ textAlign: 'center', padding: 20 }}>
                        <Text>Đang tải thông tin...</Text>
                    </div>
                )}
            </Modal>
        </Layout >
    );
};

export default ChatPage;
