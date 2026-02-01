import React, { useState, useEffect, useRef } from 'react';
import {
    Layout,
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
    Tooltip,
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
    LockOutlined,
    UsbOutlined,
} from '@ant-design/icons';
import {
    generateKeyPair,
    exportPrivateKey,
    exportPublicKey,
    importPrivateKey,
    importPublicKey,
    encryptMessage,
    decryptMessage
} from '../utils/cryptoUtils';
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
    const [messageApi, contextHolder] = message.useMessage();

    // Crypto State
    const [privateKey, setPrivateKey] = useState<CryptoKey | null>(null);
    const [myPublicKey, setMyPublicKey] = useState<CryptoKey | null>(null);

    // Profile Modal State
    const [profileModalVisible, setProfileModalVisible] = useState(false);

    const messagesEndRef = useRef<HTMLDivElement>(null);

    // Initialize Keys
    useEffect(() => {
        const initCrypto = async () => {
            const userId = localStorage.getItem('chatUserId');
            if (userId) {
                setCurrentUserId(userId);

                try {
                    // 1. Get latest user data from server
                    const allUsers = await chatApi.getAllUsers();
                    const meOnServer = allUsers.find(u => u.id === userId);

                    // 2. Check Local Keys
                    const storedPrivateKey = localStorage.getItem(`privKey_${userId}`);
                    const storedPublicKey = localStorage.getItem(`pubKey_${userId}`);

                    if (storedPrivateKey && storedPublicKey) {
                        try {
                            const privKey = await importPrivateKey(storedPrivateKey);
                            const pubKey = await importPublicKey(storedPublicKey);
                            setPrivateKey(privKey);
                            setMyPublicKey(pubKey);
                            console.log('Loaded existing key pair');

                            // 3. Sync with Server if missing or mismatched (FORCE SYNC)
                            if (meOnServer && meOnServer.publicKey !== storedPublicKey) {
                                console.log('Public Key mismatch or missing on server, updating...');
                                await chatApi.updateUser(userId, { publicKey: storedPublicKey });
                                messageApi.success('Đã đồng bộ lại khóa bảo mật với hệ thống');
                            }
                        } catch (e) {
                            console.error('Failed to import keys, regenerating...', e);
                            await generateAndSaveKeys(userId);
                        }
                    } else {
                        await generateAndSaveKeys(userId);
                    }
                } catch (err) {
                    console.error("Init crypto error", err);
                }
            }
        };

        initCrypto();
    }, []);

    const generateAndSaveKeys = async (userId: string) => {
        console.log('Generating new RSA key pair...');
        try {
            const keyPair = await generateKeyPair();
            const exportedPriv = await exportPrivateKey(keyPair.privateKey);
            const exportedPub = await exportPublicKey(keyPair.publicKey);

            // Save Key Pair locally
            localStorage.setItem(`privKey_${userId}`, exportedPriv);
            localStorage.setItem(`pubKey_${userId}`, exportedPub);

            setPrivateKey(keyPair.privateKey);
            setMyPublicKey(keyPair.publicKey);

            // Upload Public Key to Server
            await chatApi.updateUser(userId, { publicKey: exportedPub });
            console.log('Keys generated and saved.');
            messageApi.success('Đã tạo khóa bảo mật mới cho thiết bị này');
        } catch (error) {
            console.error('Key generation failed:', error);
            messageApi.error('Lỗi khởi tạo mã hóa');
        }
    };

    // Load users on mount and refresh periodcally
    useEffect(() => {
        loadUsers();
        const interval = setInterval(loadUsers, 30000);
        return () => clearInterval(interval);
    }, []);

    // Load users on mount
    useEffect(() => {
        loadUsers();
    }, []);

    const loadUsers = async () => {
        try {
            const usersData = await chatApi.getAllUsers();
            console.log('Loaded users:', usersData);
            setUsers(usersData);
        } catch (error: any) {
            console.error('Failed to load users:', error);
            console.error('Error response:', error.response);
            messageApi.error(`Failed to load users: ${error.response?.data?.error || error.message || 'Unknown error'}`);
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
            messageApi.info(`Incoming call from ${data.callerName}`);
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
        if (!currentUserId || !privateKey) {
            if (!privateKey) messageApi.warning('Đang tải khóa bảo mật...');
            return;
        }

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

                // DECRYPT MESSAGES
                const decryptedHistory = await Promise.all(history.map(async (msg) => {
                    try {
                        const decryptedContent = await decryptMessage(msg.content, privateKey, currentUserId);
                        return { ...msg, content: decryptedContent };
                    } catch (e) {
                        return { ...msg, content: '🔒 Tin nhắn được bảo mật (Không thể giải mã)' };
                    }
                }));

                setMessages(decryptedHistory.reverse()); // Show newest at bottom
            }

        } catch (error) {
            console.error('Error selecting user:', error);
            messageApi.error('Failed to load conversation');
        } finally {
            setLoading(false);
        }
    };

    const handleSendMessage = async () => {
        if (!inputMessage.trim() || !currentConversationId || !currentUserId || !selectedUser) return;
        if (!privateKey) {
            messageApi.error('Chưa có khóa bảo mật. Vui lòng tải lại trang.');
            return;
        }

        try {
            // 1. Prepare Keys
            const publicKeys: { [userId: string]: CryptoKey } = {};

            // 1.1 My Key
            if (myPublicKey) {
                publicKeys[currentUserId] = myPublicKey;
            } else {
                messageApi.error('Lỗi: Không tìm thấy khóa công khai của bạn.');
                return;
            }

            // 1.2 Recipient Key
            try {
                const freshRecipient = await chatApi.getUser(selectedUser.id);
                if (freshRecipient && freshRecipient.publicKey) {
                    const recipientKey = await importPublicKey(freshRecipient.publicKey);
                    publicKeys[selectedUser.id] = recipientKey;
                }
            } catch (e) {
                const localRecipient = users.find(u => u.id === selectedUser.id);
                if (localRecipient?.publicKey) {
                    try { publicKeys[selectedUser.id] = await importPublicKey(localRecipient.publicKey); } catch { }
                }
            }
            if (!publicKeys[selectedUser.id]) messageApi.warning('Người nhận chưa có khóa, họ sẽ không đọc được tin này.');

            // 2. Encrypt
            console.log('Encrypting keys:', Object.keys(publicKeys));
            const encryptedContent = await encryptMessage(inputMessage, publicKeys);

            // 3. Send (Backend stores as-is)
            const msg = await chatApi.sendMessage(currentUserId, currentConversationId, encryptedContent);

            // 4. Optimistic Update (Show plaintext immediately)
            setMessages([...messages, { ...msg, content: inputMessage }]);
            setInputMessage('');
        } catch (error: any) {
            console.error('Send error:', error);
            messageApi.error(error.response?.data?.error || 'Failed to send message');
        }
    };

    // Real-time Message Listener
    useEffect(() => {
        const handleNewMessage = async (msg: any) => {
            // Only handle messages for current conversation
            if (msg.conversationId === currentConversationId) {
                // Deduplicate: If message already exists (e.g. optimistic update), ignore
                // We'll check inside setState to be safe, but can also check messages ref if available.
                // Since we need to decrypt first, we can't check state immediately inside async easily.
                // But we can check after decryption.

                let content = msg.content;
                // If it's not my message, decrypt it. If it is mine, I likely have it, or I can decrypt it too.
                // Decrypting everything ensures data consistency.
                if (privateKey && currentUserId) {
                    try {
                        content = await decryptMessage(msg.content, privateKey, currentUserId);
                    } catch (e) {
                        console.error('Decryption failed for RT message:', e);
                        content = '🔒 Tin nhắn được bảo mật (Không thể giải mã)';
                    }
                }

                setMessages(prev => {
                    if (prev.some(m => m.id === msg.id)) return prev;
                    return [...prev, { ...msg, content }];
                });
            }
        };

        signalRService.onReceiveMessage(handleNewMessage);

        return () => {
            signalRService.offReceiveMessage(handleNewMessage);
        };
    }, [currentConversationId, privateKey, currentUserId]); // Re-subscribe when conversation changes

    // Derived current user
    const currentUser = users.find(u => u.id === currentUserId);
    const activeRecipient = selectedUser ? users.find(u => u.id === selectedUser.id) : null;
    const recipientHasKey = !!activeRecipient?.publicKey;

    return (
        <Layout style={{ minHeight: '100vh', background: '#0f0f23' }}>
            {contextHolder}
            <Header style={{
                background: 'linear-gradient(90deg, #1a1a2e 0%, #16213e 100%)',
                padding: '0 24px',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'space-between',
                height: 64,
                borderBottom: '1px solid rgba(255,255,255,0.1)'
            }}>
                <div style={{ display: 'flex', alignItems: 'center' }}>
                    <UsbOutlined style={{ fontSize: 24, color: '#1890ff', marginRight: 12 }} />
                    <Title level={4} style={{ color: '#fff', margin: 0 }}>
                        USB Security
                        {selectedUser && (
                            <span style={{ marginLeft: 16, fontSize: 14, fontWeight: 'normal', color: 'rgba(255,255,255,0.6)' }}>
                                / {selectedUser.fullName}
                                {recipientHasKey ? (
                                    <Tooltip title="Mã hóa đầu cuối: Đã kích hoạt">
                                        <LockOutlined style={{ color: '#52c41a', marginLeft: 8 }} />
                                    </Tooltip>
                                ) : (
                                    <Tooltip title="Chưa có khóa bảo mật (Tin nhắn có thể không gửi được)">
                                        <LockOutlined style={{ color: '#ff4d4f', marginLeft: 8 }} />
                                    </Tooltip>
                                )}
                            </span>
                        )}
                    </Title>
                </div>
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
                                    if (!userId) return messageApi.error('Not logged in');
                                    const room = await chatApi.createRoom(userId);
                                    messageApi.success(`Created Room: ${room.code}`);
                                    window.location.href = `/chat/meeting/${room.code}`;
                                } catch (error) {
                                    messageApi.error('Failed to create room');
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
                                            {new Date(msg.timestamp).toLocaleString([], { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit' })}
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
                            {users.filter(u => u.id !== currentUserId).map(user => (
                                <div
                                    key={user.id}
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
                            ))}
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
                        <Descriptions.Item label="Mã hóa & Bảo mật">
                            <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                                <div>
                                    {myPublicKey ? (
                                        <Tag color="success" icon={<LockOutlined />}>Đã có khóa bảo mật</Tag>
                                    ) : (
                                        <Tag color="error">Chưa có khóa</Tag>
                                    )}
                                </div>
                                <Button
                                    size="small"
                                    type="dashed"
                                    danger
                                    icon={<SafetyCertificateOutlined />}
                                    onClick={async () => {
                                        Modal.confirm({
                                            title: 'Tạo lại khóa bảo mật?',
                                            content: 'Hành động này sẽ tạo cặp khóa mới. Bạn sẽ không thể giải mã các tin nhắn cũ được gửi bằng khóa cũ nữa. Bạn có chắc chắn không?',
                                            okText: 'Tạo lại khóa',
                                            cancelText: 'Hủy',
                                            onOk: async () => {
                                                if (currentUser?.id) {
                                                    await generateAndSaveKeys(currentUser.id);
                                                }
                                            }
                                        });
                                    }}
                                >
                                    Tạo lại khóa bảo mật
                                </Button>
                            </div>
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
