import React, { useState, useEffect } from 'react';
import {
    Table, Button, Tag, Space, Modal, Input, Select,
    message, Card, List, Popconfirm
} from 'antd';
import {
    TeamOutlined,
    PlusOutlined,
    DesktopOutlined,
    DeleteOutlined
} from '@ant-design/icons';
import axios from 'axios';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

interface DeviceGroup {
    id: string;
    name: string;
    description?: string;
    policy: string;
    members: string[];
    createdAt: string;
    createdBy: string;
}

const GroupsPage: React.FC = () => {
    const [groups, setGroups] = useState<DeviceGroup[]>([]);
    const [loading, setLoading] = useState(true);
    const [createModalVisible, setCreateModalVisible] = useState(false);
    const [newGroup, setNewGroup] = useState({
        name: '',
        description: '',
        policy: 'BlockAll'
    });

    const fetchGroups = async () => {
        try {
            const token = localStorage.getItem('token');
            const response = await axios.get(`${API_URL}/api/groups`, {
                headers: { Authorization: `Bearer ${token}` }
            });
            setGroups(response.data);
        } catch (error) {
            console.error('Failed to fetch groups');
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchGroups();
    }, []);

    const handleCreate = async () => {
        try {
            const token = localStorage.getItem('token');
            await axios.post(`${API_URL}/api/groups`, newGroup, {
                headers: { Authorization: `Bearer ${token}` }
            });
            message.success('Đã tạo nhóm mới');
            setCreateModalVisible(false);
            setNewGroup({ name: '', description: '', policy: 'BlockAll' });
            fetchGroups();
        } catch (error) {
            message.error('Failed to create group');
        }
    };

    const policyColors: Record<string, string> = {
        BlockAll: 'red',
        AllowAll: 'green',
        WhitelistOnly: 'blue',
        AllowWithLogging: 'orange'
    };

    const policyLabels: Record<string, string> = {
        BlockAll: 'Chặn tất cả',
        AllowAll: 'Cho phép tất cả',
        WhitelistOnly: 'Chỉ Whitelist',
        AllowWithLogging: 'Cho phép + Log'
    };

    const columns = [
        {
            title: 'Tên nhóm',
            dataIndex: 'name',
            key: 'name',
            render: (text: string) => (
                <Space>
                    <TeamOutlined />
                    <strong>{text}</strong>
                </Space>
            )
        },
        {
            title: 'Mô tả',
            dataIndex: 'description',
            key: 'description',
            render: (text?: string) => text || '-'
        },
        {
            title: 'Chính sách',
            dataIndex: 'policy',
            key: 'policy',
            render: (policy: string) => (
                <Tag color={policyColors[policy] || 'default'}>
                    {policyLabels[policy] || policy}
                </Tag>
            )
        },
        {
            title: 'Số thành viên',
            dataIndex: 'members',
            key: 'members',
            render: (members: string[]) => (
                <Tag icon={<DesktopOutlined />}>{members?.length || 0} máy</Tag>
            )
        },
        {
            title: 'Ngày tạo',
            dataIndex: 'createdAt',
            key: 'createdAt',
            render: (text: string) => new Date(text).toLocaleString('vi-VN')
        },
        {
            title: 'Người tạo',
            dataIndex: 'createdBy',
            key: 'createdBy'
        }
    ];

    return (
        <div>
            <div style={{ marginBottom: 16, display: 'flex', justifyContent: 'space-between' }}>
                <h2><TeamOutlined /> Quản lý Nhóm</h2>
                <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => setCreateModalVisible(true)}
                >
                    Tạo nhóm mới
                </Button>
            </div>

            <Table
                columns={columns}
                dataSource={groups}
                loading={loading}
                rowKey="id"
                expandable={{
                    expandedRowRender: (record) => (
                        <Card size="small" title="Thành viên trong nhóm">
                            {record.members && record.members.length > 0 ? (
                                <List
                                    size="small"
                                    dataSource={record.members}
                                    renderItem={(member) => (
                                        <List.Item>
                                            <DesktopOutlined /> {member}
                                        </List.Item>
                                    )}
                                />
                            ) : (
                                <p>Chưa có thành viên</p>
                            )}
                        </Card>
                    )
                }}
            />

            <Modal
                title="Tạo nhóm mới"
                open={createModalVisible}
                onOk={handleCreate}
                onCancel={() => setCreateModalVisible(false)}
                okText="Tạo"
                cancelText="Hủy"
            >
                <div style={{ marginBottom: 16 }}>
                    <label>Tên nhóm:</label>
                    <Input
                        value={newGroup.name}
                        onChange={(e) => setNewGroup({ ...newGroup, name: e.target.value })}
                        placeholder="Ví dụ: Phòng Kế toán"
                    />
                </div>
                <div style={{ marginBottom: 16 }}>
                    <label>Mô tả:</label>
                    <Input.TextArea
                        value={newGroup.description}
                        onChange={(e) => setNewGroup({ ...newGroup, description: e.target.value })}
                        placeholder="Mô tả về nhóm này..."
                    />
                </div>
                <div style={{ marginBottom: 16 }}>
                    <label>Chính sách:</label>
                    <Select
                        style={{ width: '100%' }}
                        value={newGroup.policy}
                        onChange={(value) => setNewGroup({ ...newGroup, policy: value })}
                    >
                        <Select.Option value="BlockAll">
                            <Tag color="red">Chặn tất cả</Tag> - USB phải xin phép
                        </Select.Option>
                        <Select.Option value="WhitelistOnly">
                            <Tag color="blue">Chỉ Whitelist</Tag> - Chỉ cho phép USB đã duyệt
                        </Select.Option>
                        <Select.Option value="AllowWithLogging">
                            <Tag color="orange">Cho phép + Log</Tag> - Cho phép nhưng ghi log
                        </Select.Option>
                        <Select.Option value="AllowAll">
                            <Tag color="green">Cho phép tất cả</Tag> - Không chặn (không khuyến khích)
                        </Select.Option>
                    </Select>
                </div>
            </Modal>
        </div>
    );
};

export default GroupsPage;
