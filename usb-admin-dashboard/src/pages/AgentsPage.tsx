import React, { useState, useEffect } from 'react';
import { Table, Tag, Space, Card, Statistic, Row, Col } from 'antd';
import {
    DesktopOutlined,
    CheckCircleOutlined,
    CloseCircleOutlined,
    SyncOutlined
} from '@ant-design/icons';
import axios from 'axios';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';

interface Agent {
    id: string;
    agentId: string;
    machineName: string;
    ipAddress?: string;
    status: string;
    lastSeen?: string;
    osVersion?: string;
    agentVersion?: string;
    groupId?: string;
}

const AgentsPage: React.FC = () => {
    const [agents, setAgents] = useState<Agent[]>([]);
    const [loading, setLoading] = useState(true);

    const fetchAgents = async () => {
        try {
            const token = localStorage.getItem('token');
            const response = await axios.get(`${API_URL}/api/agents`, {
                headers: { Authorization: `Bearer ${token}` }
            });
            setAgents(response.data);
        } catch (error) {
            console.error('Failed to fetch agents');
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchAgents();
        const interval = setInterval(fetchAgents, 30000); // Refresh every 30s
        return () => clearInterval(interval);
    }, []);

    const onlineCount = agents.filter(a => a.status === 'Online').length;
    const offlineCount = agents.filter(a => a.status !== 'Online').length;

    const columns = [
        {
            title: 'Agent ID',
            dataIndex: 'agentId',
            key: 'agentId',
            render: (text: string) => <strong>{text}</strong>
        },
        {
            title: 'Machine Name',
            dataIndex: 'machineName',
            key: 'machineName',
            render: (text: string) => (
                <Space>
                    <DesktopOutlined />
                    {text}
                </Space>
            )
        },
        {
            title: 'IP Address',
            dataIndex: 'ipAddress',
            key: 'ipAddress',
            render: (text?: string) => text || '-'
        },
        {
            title: 'Status',
            dataIndex: 'status',
            key: 'status',
            render: (status: string) => {
                const color = status === 'Online' ? 'green' : status === 'Offline' ? 'default' : 'red';
                const icon = status === 'Online' ? <CheckCircleOutlined /> : <CloseCircleOutlined />;
                return <Tag color={color} icon={icon}>{status}</Tag>;
            }
        },
        {
            title: 'Last Seen',
            dataIndex: 'lastSeen',
            key: 'lastSeen',
            render: (text?: string) => text ? new Date(text).toLocaleString('vi-VN') : '-'
        },
        {
            title: 'OS Version',
            dataIndex: 'osVersion',
            key: 'osVersion',
            render: (text?: string) => text || '-'
        },
        {
            title: 'Agent Version',
            dataIndex: 'agentVersion',
            key: 'agentVersion',
            render: (text?: string) => text ? <Tag color="blue">v{text}</Tag> : '-'
        }
    ];

    return (
        <div>
            <h2>Agents (Máy tính)</h2>

            <Row gutter={16} style={{ marginBottom: 24 }}>
                <Col span={8}>
                    <Card>
                        <Statistic
                            title="Tổng số Agents"
                            value={agents.length}
                            prefix={<DesktopOutlined />}
                        />
                    </Card>
                </Col>
                <Col span={8}>
                    <Card>
                        <Statistic
                            title="Đang Online"
                            value={onlineCount}
                            valueStyle={{ color: '#3f8600' }}
                            prefix={<CheckCircleOutlined />}
                        />
                    </Card>
                </Col>
                <Col span={8}>
                    <Card>
                        <Statistic
                            title="Offline"
                            value={offlineCount}
                            valueStyle={{ color: '#999' }}
                            prefix={<CloseCircleOutlined />}
                        />
                    </Card>
                </Col>
            </Row>

            <Table
                columns={columns}
                dataSource={agents}
                loading={loading}
                rowKey="id"
                pagination={{ pageSize: 10 }}
            />
        </div>
    );
};

export default AgentsPage;
