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
} from 'antd';
import {
    SendOutlined,
    UserOutlined,
    DesktopOutlined,
    SafetyCertificateOutlined,
} from '@ant-design/icons';
import { chatApi, type ChatUser, type ChatMessage } from '../services/chatApi';
import VideoCallModal from '../components/VideoCallModal';
import signalRService from '../services/signalr';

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
                        InsiderChat - Secure Internal Messaging
                    </Title>
                </Space>

                {/* Admin Dashboard Access Button */}
                {localStorage.getItem('chatUserRole') === 'Admin' && (
                    <Button
                        type="primary"
                        icon={<DesktopOutlined />}
                        onClick={() => window.location.href = '/login'}
                        style={{ background: '#52c41a', borderColor: '#52c41a' }}
                    >
                        Admin Dashboard
                    </Button>
                )}
            </Header>

            <Layout>
                {/* Users Sidebar */}
                <Sider width={300} style={{ background: '#1a1a2e', borderRight: '1px solid rgba(255,255,255,0.1)' }}>
                    <div style={{ padding: 16 }}>
                        <Title level={5} style={{ color: '#fff', marginBottom: 16 }}>Online Users</Title>
                        <List
                            dataSource={users}
                            renderItem={(user) => (
                                <Card
                                    hoverable
                                    style={{
                                        marginBottom: 8,
                                        background: selectedUser?.id === user.id ? '#1890ff' : '#1f1f1f',
                                        borderColor: '#303030'
                                    }}
                                    onClick={() => handleUserSelect(user)}
                                >
                                    <Space direction="vertical" size={4} style={{ width: '100%' }}>
                                        <Space>
                                            <Badge status={user.isOnline ? 'success' : 'default'} />
                                            <Avatar icon={<UserOutlined />} />
                                            <div>
                                                <Text strong style={{ color: '#fff' }}>{user.fullName}</Text>
                                                <br />
                                                <Text type="secondary" style={{ fontSize: 12 }}>@{user.username}</Text>
                                            </div>
                                        </Space>

                                        {/* Insider Threat Indicator */}
                                        {user.linkedAgentId && (
                                            <Tag color="blue" icon={<DesktopOutlined />} style={{ fontSize: 11 }}>
                                                Agent: {user.linkedAgentId}
                                            </Tag>
                                        )}
                                    </Space>
                                </Card>
                            )}
                        />
                    </div>
                </Sider>

                {/* Chat Area */}
                <Content style={{ padding: 24 }}>
                    {selectedUser ? (
                        <Card
                            title={
                                <Space>
                                    <Avatar icon={<UserOutlined />} />
                                    <div>
                                        <Text strong style={{ fontSize: 16 }}>{selectedUser.fullName}</Text>
                                        {selectedUser.linkedAgentId && (
                                            <div>
                                                <Tag color="green" icon={<DesktopOutlined />}>
                                                    Workstation Active
                                                </Tag>
                                            </div>
                                        )}
                                    </div>
                                </Space>
                            }
                            style={{ height: 'calc(100vh - 120px)', display: 'flex', flexDirection: 'column' }}
                            bodyStyle={{ flex: 1, display: 'flex', flexDirection: 'column', overflow: 'hidden' }}
                        >
                            {/* Messages */}
                            <div style={{ flex: 1, overflowY: 'auto', marginBottom: 16 }}>
                                {messages.map((msg) => (
                                    <div key={msg.id} style={{ marginBottom: 12 }}>
                                        <Card size="small" style={{
                                            maxWidth: '70%',
                                            marginLeft: msg.senderId === currentUserId ? 'auto' : 0,
                                            background: msg.senderId === currentUserId ? '#1890ff' : '#16213e',
                                        }}>
                                            <Text style={{ color: '#fff' }}>{msg.content}</Text>
                                            <div>
                                                <Text type="secondary" style={{ fontSize: 11 }}>
                                                    {new Date(msg.timestamp).toLocaleTimeString()}
                                                </Text>
                                            </div>
                                        </Card>
                                    </div>
                                ))}
                                <div ref={messagesEndRef} />
                            </div>

                            {/* Input */}
                            <Space.Compact style={{ width: '100%' }}>
                                <TextArea
                                    value={inputMessage}
                                    onChange={(e) => setInputMessage(e.target.value)}
                                    placeholder="Type a message..."
                                    autoSize={{ minRows: 1, maxRows: 4 }}
                                    onPressEnter={(e) => {
                                        if (!e.shiftKey) {
                                            e.preventDefault();
                                            handleSendMessage();
                                        }
                                    }}
                                />
                                <Button type="primary" icon={<SendOutlined />} onClick={handleSendMessage} loading={loading}>
                                    Send
                                </Button>
                            </Space.Compact>
                        </Card>
                    ) : (
                        <div style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', height: '100%' }}>
                            <Text type="secondary" style={{ fontSize: 18 }}>Select a user to start chatting</Text>
                        </div>
                    )}
                </Content>
            </Layout>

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

export default ChatPage;
