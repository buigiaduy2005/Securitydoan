import React, { useEffect, useState } from 'react';
import { Table, Card, Button, Tag, Space, message, Typography, Popconfirm, Modal, Form, Select } from 'antd';
import { UserOutlined, ScanOutlined, DesktopOutlined, SafetyOutlined, UserAddOutlined, DeleteOutlined, EditOutlined } from '@ant-design/icons';
import { chatApi, type ChatUser } from '../services/chatApi';
import FaceRegistrationModal from '../components/FaceRegistrationModal';
import CreateUserModal from '../components/CreateUserModal';
import VideoCallModal from '../components/VideoCallModal';
import signalRService from '../services/signalr';
import { VideoCameraOutlined } from '@ant-design/icons';

const { Title } = Typography;

const UsersPage: React.FC = () => {
    const [messageApi, contextHolder] = message.useMessage();
    const [users, setUsers] = useState<ChatUser[]>([]);
    const [loading, setLoading] = useState(false);

    // Modal state
    const [modalVisible, setModalVisible] = useState(false);
    const [createModalVisible, setCreateModalVisible] = useState(false);
    const [editModalVisible, setEditModalVisible] = useState(false);
    const [selectedUser, setSelectedUser] = useState<{ id: string, username: string, role?: string } | null>(null);

    const [form] = Form.useForm();

    // Video Call State
    const [videoModalVisible, setVideoModalVisible] = useState(false);
    const [callTargetUser, setCallTargetUser] = useState<{ id: string, username: string } | undefined>(undefined);
    const [incomingCallData, setIncomingCallData] = useState<{ callerId: string, callerName: string, offer: any } | undefined>(undefined);
    const [isIncomingCall, setIsIncomingCall] = useState(false);

    const loadUsers = async () => {
        setLoading(true);
        try {
            const data = await chatApi.getAllUsers();
            setUsers(data);
        } catch (error) {
            messageApi.error('Failed to load users');
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadUsers();

        // Listen for incoming calls
        signalRService.onCallReceived((data) => {
            console.log('Incoming call received:', data);
            setIncomingCallData(data);
            setIsIncomingCall(true);
            setVideoModalVisible(true);

            // Play ringtone? (Optional)
            messageApi.info(`Incoming call from ${data.callerName}`);
        });

    }, []);

    const handleVideoCall = (user: ChatUser) => {
        setCallTargetUser({ id: user.id, username: user.username });
        setIsIncomingCall(false);
        setIncomingCallData(undefined);
        setVideoModalVisible(true);
    };

    const handleRegisterFace = (user: ChatUser) => {
        setSelectedUser({ id: user.id, username: user.username });
        setModalVisible(true);
    };

    const handleModalClose = () => {
        setModalVisible(false);
        setSelectedUser(null);
        // Reload users to update FaceID status
        loadUsers();
    };

    const handleDelete = async (userId: string) => {
        try {
            await chatApi.deleteUser(userId);
            messageApi.success('User deleted successfully');
            loadUsers();
        } catch (error) {
            messageApi.error('Failed to delete user');
        }
    };

    const handleEditClick = (user: ChatUser) => {
        setSelectedUser({ id: user.id, username: user.username, role: user.role });
        form.setFieldsValue({ role: user.role });
        setEditModalVisible(true);
    };

    const handleUpdateUser = async () => {
        try {
            const values = await form.validateFields();
            if (selectedUser) {
                await chatApi.updateUser(selectedUser.id, { role: values.role });
                messageApi.success('User updated successfully');
                setEditModalVisible(false);
                loadUsers();
            }
        } catch (error) {
            messageApi.error('Failed to update user');
        }
    };

    const columns = [
        {
            title: 'Username',
            dataIndex: 'username',
            key: 'username',
            render: (text: string) => <Space><UserOutlined /> {text}</Space>,
        },
        {
            title: 'Full Name',
            dataIndex: 'fullName',
            key: 'fullName',
        },
        {
            title: 'Role',
            dataIndex: 'role',
            key: 'role',
            render: (role: string) => (
                <Tag color={role === 'Admin' ? 'red' : 'blue'}>
                    {role}
                </Tag>
            ),
        },
        {
            title: 'Workstation',
            dataIndex: 'linkedAgentId',
            key: 'linkedAgentId',
            render: (agentId: string) => agentId ? (
                <Tag icon={<DesktopOutlined />} color="cyan">{agentId}</Tag>
            ) : <span style={{ color: '#aaa' }}>Unlinked</span>,
        },
        {
            title: 'FaceID',
            key: 'faceId',
            render: (_: any, record: ChatUser) => (
                record.faceDescriptor ? (
                    <Tag icon={<SafetyOutlined />} color="success">Registered</Tag>
                ) : (
                    <Tag color="default">Not Set</Tag>
                )
            ),
        },
        {
            title: 'Actions',
            key: 'actions',
            render: (_: any, record: ChatUser) => (
                <Space>
                    <Button
                        type="primary"
                        ghost
                        size="small"
                        icon={<ScanOutlined />}
                        onClick={() => handleRegisterFace(record)}
                    >
                        Setup FaceID
                    </Button>
                    <Button
                        type="default"
                        size="small"
                        icon={<VideoCameraOutlined />}
                        onClick={() => handleVideoCall(record)}
                        title="Video Call"
                        style={{ color: '#eb2f96', borderColor: '#eb2f96' }}
                    >
                        Call
                    </Button>
                    <Button
                        icon={<EditOutlined />}
                        size="small"
                        onClick={() => handleEditClick(record)}
                    />
                    <Popconfirm
                        title="Are you sure to delete this user?"
                        onConfirm={() => handleDelete(record.id)}
                        okText="Yes"
                        cancelText="No"
                        disabled={record.role === 'Admin' && record.username === 'admin'}
                    >
                        <Button
                            type="primary"
                            danger
                            size="small"
                            icon={<DeleteOutlined />}
                            disabled={record.role === 'Admin' && record.username === 'admin'}
                        />
                    </Popconfirm>
                </Space>
            ),
        },
    ];

    return (
        <div style={{ padding: 24 }}>
            {contextHolder}
            <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 24 }}>
                <Title level={2}>
                    <UserOutlined /> User Management
                </Title>
                <Space>
                    <Button type="primary" icon={<UserAddOutlined />} onClick={() => setCreateModalVisible(true)}>
                        Create User
                    </Button>
                    <Button onClick={loadUsers}>Refresh</Button>
                </Space>
            </div>

            <Card bordered={false}>
                <Table
                    columns={columns}
                    dataSource={users}
                    rowKey="id"
                    loading={loading}
                />
            </Card>

            {selectedUser && (
                <FaceRegistrationModal
                    visible={modalVisible}
                    userId={selectedUser.id}
                    username={selectedUser.username}
                    onClose={handleModalClose}
                />
            )}

            <CreateUserModal
                visible={createModalVisible}
                onClose={() => setCreateModalVisible(false)}
                onSuccess={() => { loadUsers(); }}
            />

            <Modal
                title={`Edit User: ${selectedUser?.username}`}
                open={editModalVisible}
                onOk={handleUpdateUser}
                onCancel={() => setEditModalVisible(false)}
            >
                <Form form={form} layout="vertical">
                    <Form.Item name="role" label="Role" rules={[{ required: true }]}>
                        <Select>
                            <Select.Option value="Employee">Employee</Select.Option>
                            <Select.Option value="Manager">Manager</Select.Option>
                            <Select.Option value="Admin">Admin</Select.Option>
                        </Select>
                    </Form.Item>
                </Form>
            </Modal>

            <VideoCallModal
                visible={videoModalVisible}
                onClose={() => setVideoModalVisible(false)}
                targetUserId={callTargetUser?.id}
                targetUserName={callTargetUser?.username}
                isIncomingCall={isIncomingCall}
                incomingCallerId={incomingCallData?.callerId}
                incomingCallerName={incomingCallData?.callerName}
                incomingOffer={incomingCallData?.offer}
            />
        </div>
    );
};

export default UsersPage;
