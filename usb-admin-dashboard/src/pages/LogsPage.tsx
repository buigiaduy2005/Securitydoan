import React, { useState, useEffect } from 'react';
import { Table, Tag, Input, Select, DatePicker, Space, Card, Statistic, Row, Col } from 'antd';
import {
    HistoryOutlined,
    StopOutlined,
    CheckCircleOutlined,
    ClockCircleOutlined
} from '@ant-design/icons';
import axios from 'axios';
import dayjs from 'dayjs';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

interface UsbLog {
    id: string;
    serialNumber: string;
    deviceName: string;
    eventType: string;
    machineName: string;
    userName: string;
    timestamp: string;
    notes?: string;
}

interface LogStats {
    totalEvents: number;
    blockedCount: number;
    allowedCount: number;
    approvedCount: number;
    rejectedCount: number;
    revokedCount: number;
    uniqueDevices: number;
    uniqueMachines: number;
}

const LogsPage: React.FC = () => {
    const [logs, setLogs] = useState<UsbLog[]>([]);
    const [stats, setStats] = useState<LogStats | null>(null);
    const [loading, setLoading] = useState(true);
    const [filter, setFilter] = useState({
        serial: '',
        eventType: '',
        limit: 100
    });

    const fetchLogs = async () => {
        try {
            setLoading(true);
            const token = localStorage.getItem('token');

            const params = new URLSearchParams();
            params.append('limit', filter.limit.toString());
            if (filter.serial) params.append('serialNumber', filter.serial);

            const [logsRes, statsRes] = await Promise.all([
                axios.get(`${API_URL}/api/logs?${params}`, {
                    headers: { Authorization: `Bearer ${token}` }
                }),
                axios.get(`${API_URL}/api/logs/stats`, {
                    headers: { Authorization: `Bearer ${token}` }
                })
            ]);

            setLogs(logsRes.data);
            setStats(statsRes.data);
        } catch (error) {
            console.error('Failed to fetch logs');
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchLogs();
    }, [filter]);

    const eventTypeColors: Record<string, string> = {
        Blocked: 'red',
        Allowed: 'green',
        Approved: 'blue',
        Rejected: 'orange',
        Revoked: 'purple',
        Inserted: 'cyan',
        Removed: 'default'
    };

    const eventTypeTranslations: Record<string, string> = {
        Blocked: 'Đã chặn',
        Allowed: 'Cho phép',
        Approved: 'Đã duyệt',
        Rejected: 'Từ chối',
        Revoked: 'Thu hồi',
        Inserted: 'Đã cắm',
        Removed: 'Đã rút'
    };

    const columns = [
        {
            title: 'Thời gian',
            dataIndex: 'timestamp',
            key: 'timestamp',
            width: 170,
            render: (text: string) => (
                <Space>
                    <ClockCircleOutlined />
                    {new Date(text).toLocaleString('vi-VN')}
                </Space>
            )
        },
        {
            title: 'Sự kiện',
            dataIndex: 'eventType',
            key: 'eventType',
            width: 120,
            render: (type: string) => (
                <Tag color={eventTypeColors[type] || 'default'}>
                    {eventTypeTranslations[type] || type}
                </Tag>
            )
        },
        {
            title: 'Số Serial',
            dataIndex: 'serialNumber',
            key: 'serialNumber',
            render: (text: string) => <code>{text}</code>
        },
        {
            title: 'Tên thiết bị',
            dataIndex: 'deviceName',
            key: 'deviceName'
        },
        {
            title: 'Máy trạm',
            dataIndex: 'machineName',
            key: 'machineName'
        },
        {
            title: 'Người dùng',
            dataIndex: 'userName',
            key: 'userName'
        },
        {
            title: 'Ghi chú',
            dataIndex: 'notes',
            key: 'notes',
            render: (text?: string) => text || '-'
        }
    ];

    return (
        <div>
            <h2>
                <HistoryOutlined /> Lịch sử USB Logs
            </h2>

            {stats && (
                <Row gutter={16} style={{ marginBottom: 24 }}>
                    <Col span={4}>
                        <Card size="small">
                            <Statistic title="Tổng sự kiện" value={stats.totalEvents} />
                        </Card>
                    </Col>
                    <Col span={4}>
                        <Card size="small">
                            <Statistic
                                title="Bị chặn"
                                value={stats.blockedCount}
                                valueStyle={{ color: '#ff4d4f' }}
                                prefix={<StopOutlined />}
                            />
                        </Card>
                    </Col>
                    <Col span={4}>
                        <Card size="small">
                            <Statistic
                                title="Được phê duyệt"
                                value={stats.approvedCount}
                                valueStyle={{ color: '#52c41a' }}
                                prefix={<CheckCircleOutlined />}
                            />
                        </Card>
                    </Col>
                    <Col span={4}>
                        <Card size="small">
                            <Statistic title="Bị từ chối" value={stats.rejectedCount} />
                        </Card>
                    </Col>
                    <Col span={4}>
                        <Card size="small">
                            <Statistic title="USB khác nhau" value={stats.uniqueDevices} />
                        </Card>
                    </Col>
                    <Col span={4}>
                        <Card size="small">
                            <Statistic title="Máy tính" value={stats.uniqueMachines} />
                        </Card>
                    </Col>
                </Row>
            )}

            <Space style={{ marginBottom: 16 }}>
                <Input.Search
                    placeholder="Tìm theo Serial..."
                    style={{ width: 250 }}
                    onSearch={(value) => setFilter({ ...filter, serial: value })}
                    allowClear
                />
                <Select
                    style={{ width: 150 }}
                    placeholder="Loại sự kiện"
                    allowClear
                    onChange={(value) => setFilter({ ...filter, eventType: value || '' })}
                >
                    <Select.Option value="Blocked">Blocked</Select.Option>
                    <Select.Option value="Allowed">Allowed</Select.Option>
                    <Select.Option value="Approved">Approved</Select.Option>
                    <Select.Option value="Rejected">Rejected</Select.Option>
                    <Select.Option value="Revoked">Revoked</Select.Option>
                </Select>
                <Select
                    style={{ width: 120 }}
                    value={filter.limit}
                    onChange={(value) => setFilter({ ...filter, limit: value })}
                >
                    <Select.Option value={50}>50 dòng</Select.Option>
                    <Select.Option value={100}>100 dòng</Select.Option>
                    <Select.Option value={500}>500 dòng</Select.Option>
                </Select>
            </Space>

            <Table
                columns={columns}
                dataSource={logs}
                loading={loading}
                rowKey="id"
                pagination={{ pageSize: 20 }}
                size="small"
            />
        </div>
    );
};

export default LogsPage;
