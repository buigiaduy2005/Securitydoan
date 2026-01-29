import React, { useState, useEffect } from 'react';
import { Table, Button, Tag, Space, Modal, Input, InputNumber, message, Popconfirm } from 'antd';
import { CheckOutlined, CloseOutlined, DeleteOutlined, ClockCircleOutlined } from '@ant-design/icons';
import axios from 'axios';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

interface WhitelistEntry {
    id: string;
    serialNumber: string;
    deviceName: string;
    approvedBy: string;
    approvedAt: string;
    expiresAt?: string;
    status: string;
    notes?: string;
}

const WhitelistPage: React.FC = () => {
    const [whitelist, setWhitelist] = useState<WhitelistEntry[]>([]);
    const [loading, setLoading] = useState(true);
    const [addModalVisible, setAddModalVisible] = useState(false);
    const [newEntry, setNewEntry] = useState({
        serialNumber: '',
        deviceName: '',
        expiresInHours: undefined as number | undefined,
        notes: ''
    });

    const fetchWhitelist = async () => {
        try {
            const token = localStorage.getItem('token');
            const response = await axios.get(`${API_URL}/api/whitelist`, {
                headers: { Authorization: `Bearer ${token}` }
            });
            setWhitelist(response.data);
        } catch (error) {
            message.error('Failed to load whitelist');
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchWhitelist();
    }, []);

    const handleRevoke = async (serialNumber: string) => {
        try {
            const token = localStorage.getItem('token');
            await axios.delete(`${API_URL}/api/whitelist/${serialNumber}`, {
                headers: { Authorization: `Bearer ${token}` }
            });
            message.success('USB đã bị thu hồi quyền');
            fetchWhitelist();
        } catch (error) {
            message.error('Failed to revoke');
        }
    };

    const handleAdd = async () => {
        try {
            const token = localStorage.getItem('token');
            await axios.post(`${API_URL}/api/whitelist`, newEntry, {
                headers: { Authorization: `Bearer ${token}` }
            });
            message.success('Đã thêm vào whitelist');
            setAddModalVisible(false);
            setNewEntry({ serialNumber: '', deviceName: '', expiresInHours: undefined, notes: '' });
            fetchWhitelist();
        } catch (error) {
            message.error('Failed to add');
        }
    };

    const columns = [
        {
            title: 'Serial Number',
            dataIndex: 'serialNumber',
            key: 'serialNumber',
            render: (text: string) => <code>{text}</code>
        },
        {
            title: 'Device Name',
            dataIndex: 'deviceName',
            key: 'deviceName'
        },
        {
            title: 'Approved By',
            dataIndex: 'approvedBy',
            key: 'approvedBy'
        },
        {
            title: 'Approved At',
            dataIndex: 'approvedAt',
            key: 'approvedAt',
            render: (text: string) => new Date(text).toLocaleString('vi-VN')
        },
        {
            title: 'Expires',
            dataIndex: 'expiresAt',
            key: 'expiresAt',
            render: (text?: string) => {
                if (!text) return <Tag color="green">Vĩnh viễn</Tag>;
                const expiry = new Date(text);
                const isExpired = expiry < new Date();
                return (
                    <Tag color={isExpired ? 'red' : 'orange'} icon={<ClockCircleOutlined />}>
                        {isExpired ? 'Hết hạn' : expiry.toLocaleString('vi-VN')}
                    </Tag>
                );
            }
        },
        {
            title: 'Status',
            dataIndex: 'status',
            key: 'status',
            render: (status: string) => (
                <Tag color={status === 'Active' ? 'green' : 'red'}>
                    {status === 'Active' ? 'Hoạt động' : 'Thu hồi'}
                </Tag>
            )
        },
        {
            title: 'Actions',
            key: 'actions',
            render: (_: any, record: WhitelistEntry) => (
                <Space>
                    <Popconfirm
                        title="Thu hồi quyền USB này?"
                        description="USB sẽ bị chặn khi cắm lại"
                        onConfirm={() => handleRevoke(record.serialNumber)}
                        okText="Thu hồi"
                        cancelText="Hủy"
                    >
                        <Button danger icon={<DeleteOutlined />} size="small">
                            Thu hồi
                        </Button>
                    </Popconfirm>
                </Space>
            )
        }
    ];

    return (
        <div>
            <div style={{ marginBottom: 16, display: 'flex', justifyContent: 'space-between' }}>
                <h2>Whitelist USB</h2>
                <Button type="primary" onClick={() => setAddModalVisible(true)}>
                    + Thêm USB vào Whitelist
                </Button>
            </div>

            <Table
                columns={columns}
                dataSource={whitelist}
                loading={loading}
                rowKey="id"
                pagination={{ pageSize: 10 }}
            />

            <Modal
                title="Thêm USB vào Whitelist"
                open={addModalVisible}
                onOk={handleAdd}
                onCancel={() => setAddModalVisible(false)}
                okText="Thêm"
                cancelText="Hủy"
            >
                <div style={{ marginBottom: 16 }}>
                    <label>Serial Number:</label>
                    <Input
                        value={newEntry.serialNumber}
                        onChange={(e) => setNewEntry({ ...newEntry, serialNumber: e.target.value })}
                        placeholder="Nhập Serial Number"
                    />
                </div>
                <div style={{ marginBottom: 16 }}>
                    <label>Tên thiết bị:</label>
                    <Input
                        value={newEntry.deviceName}
                        onChange={(e) => setNewEntry({ ...newEntry, deviceName: e.target.value })}
                        placeholder="Ví dụ: SanDisk Cruzer"
                    />
                </div>
                <div style={{ marginBottom: 16 }}>
                    <label>Thời hạn (giờ):</label>
                    <InputNumber
                        style={{ width: '100%' }}
                        value={newEntry.expiresInHours}
                        onChange={(value) => setNewEntry({ ...newEntry, expiresInHours: value || undefined })}
                        placeholder="Để trống = vĩnh viễn"
                        min={1}
                    />
                </div>
                <div style={{ marginBottom: 16 }}>
                    <label>Ghi chú:</label>
                    <Input.TextArea
                        value={newEntry.notes}
                        onChange={(e) => setNewEntry({ ...newEntry, notes: e.target.value })}
                        placeholder="Ghi chú thêm..."
                    />
                </div>
            </Modal>
        </div>
    );
};

export default WhitelistPage;
