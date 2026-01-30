import React, { useEffect, useState, useCallback } from 'react';
import {
    Layout,
    Table,
    Tag,
    Button,
    Space,
    Typography,
    Card,
    Modal,
    Input,
    Checkbox,
    message,
    Badge,
    Statistic,
    Row,
    Col,
    Tooltip,
    notification,
} from 'antd';
import {
    CheckCircleOutlined,
    CloseCircleOutlined,
    ClockCircleOutlined,
    UsbOutlined,
    ReloadOutlined,
    LogoutOutlined,
    BellOutlined,
    DesktopOutlined,
    SafetyCertificateOutlined,
    WarningOutlined,
} from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import { usbApi } from '../services/api';
import type { UsbRequest } from '../services/api';
import signalRService from '../services/signalr';
import type { ColumnsType } from 'antd/es/table';

const { Header, Content } = Layout;
const { Title, Text } = Typography;
const { TextArea } = Input;

const DashboardPage: React.FC = () => {
    const [requests, setRequests] = useState<UsbRequest[]>([]);
    const [loading, setLoading] = useState(false);
    const [selectedRequest, setSelectedRequest] = useState<UsbRequest | null>(null);
    const [approveModalVisible, setApproveModalVisible] = useState(false);
    const [rejectModalVisible, setRejectModalVisible] = useState(false);
    const [addToWhitelist, setAddToWhitelist] = useState(false);
    const [notes, setNotes] = useState('');
    const [reason, setReason] = useState('');
    const [ejectDevice, setEjectDevice] = useState(true);
    const [signalRConnected, setSignalRConnected] = useState(false);
    const [processingId, setProcessingId] = useState<string | null>(null);
    const navigate = useNavigate();

    // Fetch requests
    const fetchRequests = useCallback(async () => {
        setLoading(true);
        try {
            const data = await usbApi.getRequests();
            setRequests(data);
        } catch (error) {
            message.error('Không thể tải danh sách requests');
        } finally {
            setLoading(false);
        }
    }, []);

    // Connect SignalR
    useEffect(() => {
        const token = localStorage.getItem('token');
        if (!token) {
            navigate('/login');
            return;
        }

        fetchRequests();

        const connectSignalR = async () => {
            try {
                await signalRService.connect();
                setSignalRConnected(true);
            } catch (error) {
                console.error('SignalR connection failed:', error);
                setSignalRConnected(false);
            }
        };

        connectSignalR();

        // Handle new USB requests
        const handleNewRequest = (request: UsbRequest) => {
            notification.warning({
                message: 'USB MỚI ĐƯỢC PHÁT HIỆN!',
                description: (
                    <div>
                        <p><strong>Thiết bị:</strong> {request.deviceName}</p>
                        <p><strong>Serial:</strong> {request.serialNumber}</p>
                        <p><strong>Máy:</strong> {request.machineName}</p>
                    </div>
                ),
                icon: <UsbOutlined style={{ color: '#faad14' }} />,
                duration: 0,
                placement: 'topRight',
            });

            setRequests(prev => [request, ...prev]);
        };

        signalRService.onRequestReceived(handleNewRequest);
        signalRService.onConnected(() => setSignalRConnected(true));
        signalRService.onDisconnected(() => setSignalRConnected(false));

        return () => {
            signalRService.offRequestReceived(handleNewRequest);
            signalRService.disconnect();
        };
    }, [fetchRequests, navigate]);

    // Approve handler
    const handleApprove = async () => {
        if (!selectedRequest) return;

        setProcessingId(selectedRequest.id);
        try {
            await usbApi.approveRequest(selectedRequest.id, addToWhitelist, notes);
            message.success('Đã phê duyệt USB thành công!');
            setApproveModalVisible(false);
            setSelectedRequest(null);
            setNotes('');
            setAddToWhitelist(false);
            fetchRequests();
        } catch (error) {
            message.error('Lỗi khi phê duyệt');
        } finally {
            setProcessingId(null);
        }
    };

    // Reject handler
    const handleReject = async () => {
        if (!selectedRequest) return;

        setProcessingId(selectedRequest.id);
        try {
            await usbApi.rejectRequest(selectedRequest.id, reason, ejectDevice);
            message.success('Đã từ chối USB!');
            setRejectModalVisible(false);
            setSelectedRequest(null);
            setReason('');
            setEjectDevice(true);
            fetchRequests();
        } catch (error) {
            message.error('Lỗi khi từ chối');
        } finally {
            setProcessingId(null);
        }
    };

    // Logout
    const handleLogout = () => {
        localStorage.removeItem('token');
        signalRService.disconnect();
        navigate('/login');
    };

    // Statistics
    const pendingCount = requests.filter(r => r.status === 'Pending').length;
    const approvedCount = requests.filter(r => r.status === 'Approved').length;
    const rejectedCount = requests.filter(r => r.status === 'Rejected').length;

    // Table columns
    const columns: ColumnsType<UsbRequest> = [
        {
            title: 'Trạng thái',
            dataIndex: 'status',
            key: 'status',
            width: 120,
            render: (status: string) => {
                const config: Record<string, { color: string; icon: React.ReactNode }> = {
                    Pending: { color: 'warning', icon: <ClockCircleOutlined /> },
                    Approved: { color: 'success', icon: <CheckCircleOutlined /> },
                    Rejected: { color: 'error', icon: <CloseCircleOutlined /> },
                };
                const { color, icon } = config[status] || { color: 'default', icon: null };
                return <Tag color={color} icon={icon}>{status}</Tag>;
            },
        },
        {
            title: 'Thiết bị',
            dataIndex: 'deviceName',
            key: 'deviceName',
            render: (name: string, record: UsbRequest) => (
                <Space direction="vertical" size={0}>
                    <Text strong><UsbOutlined /> {name}</Text>
                    <Text type="secondary" style={{ fontSize: 12 }}>{record.serialNumber}</Text>
                </Space>
            ),
        },
        {
            title: 'Máy tính',
            dataIndex: 'machineName',
            key: 'machineName',
            render: (name: string, record: UsbRequest) => (
                <Space direction="vertical" size={0}>
                    <Text><DesktopOutlined /> {name}</Text>
                    <Text type="secondary" style={{ fontSize: 12 }}>{record.ipAddress}</Text>
                </Space>
            ),
        },
        {
            title: 'User ID',
            dataIndex: 'userId',
            key: 'userId',
        },
        {
            title: 'Thời gian',
            dataIndex: 'requestedAt',
            key: 'requestedAt',
            render: (date: string) => new Date(date).toLocaleString('vi-VN'),
        },
        {
            title: 'Hành động',
            key: 'action',
            width: 240,
            render: (_, record: UsbRequest) => (
                record.status === 'Pending' ? (
                    <Space>
                        <Button
                            type="primary"
                            icon={<CheckCircleOutlined />}
                            onClick={() => {
                                setSelectedRequest(record);
                                setApproveModalVisible(true);
                            }}
                            loading={processingId === record.id}
                        >
                            CHO PHÉP
                        </Button>
                        <Button
                            danger
                            icon={<CloseCircleOutlined />}
                            onClick={() => {
                                setSelectedRequest(record);
                                setRejectModalVisible(true);
                            }}
                            loading={processingId === record.id}
                        >
                            CHẶN
                        </Button>
                    </Space>
                ) : (
                    <Text type="secondary">
                        {record.processedBy} - {record.processedAt && new Date(record.processedAt).toLocaleString('vi-VN')}
                    </Text>
                )
            ),
        },
    ];

    return (
        <Layout style={{ minHeight: '100vh', background: '#0f0f23' }}>
            <Header style={{
                background: 'linear-gradient(90deg, #1a1a2e 0%, #16213e 100%)',
                padding: '0 24px',
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                borderBottom: '1px solid rgba(255,255,255,0.1)',
            }}>
                <Space>
                    <UsbOutlined style={{ fontSize: 28, color: '#1890ff' }} />
                    <Title level={4} style={{ margin: 0, color: '#fff' }}>
                        USB Security Dashboard
                    </Title>
                </Space>

                <Space size="large">
                    <Tooltip title={signalRConnected ? 'Real-time đang kết nối' : 'Real-time bị ngắt'}>
                        <Badge status={signalRConnected ? 'success' : 'error'} />
                        <BellOutlined style={{ fontSize: 20, color: signalRConnected ? '#52c41a' : '#ff4d4f' }} />
                    </Tooltip>
                    <Button icon={<LogoutOutlined />} onClick={handleLogout} type="text" style={{ color: '#fff' }}>
                        Đăng xuất
                    </Button>
                </Space>
            </Header>

            <Content style={{ padding: 24 }}>
                {/* Statistics Cards */}
                <Row gutter={16} style={{ marginBottom: 24 }}>
                    <Col span={6}>
                        <Card style={{ background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)', border: 'none' }}>
                            <Statistic
                                title={<Text style={{ color: 'rgba(255,255,255,0.8)' }}>Tổng Requests</Text>}
                                value={requests.length}
                                prefix={<UsbOutlined />}
                                styles={{ content: { color: '#fff' } }}
                            />
                        </Card>
                    </Col>
                    <Col span={6}>
                        <Card style={{ background: 'linear-gradient(135deg, #f093fb 0%, #f5576c 100%)', border: 'none' }}>
                            <Statistic
                                title={<Text style={{ color: 'rgba(255,255,255,0.8)' }}>Đang chờ duyệt</Text>}
                                value={pendingCount}
                                prefix={<WarningOutlined />}
                                styles={{ content: { color: '#fff' } }}
                            />
                        </Card>
                    </Col>
                    <Col span={6}>
                        <Card style={{ background: 'linear-gradient(135deg, #4facfe 0%, #00f2fe 100%)', border: 'none' }}>
                            <Statistic
                                title={<Text style={{ color: 'rgba(255,255,255,0.8)' }}>Đã phê duyệt</Text>}
                                value={approvedCount}
                                prefix={<SafetyCertificateOutlined />}
                                styles={{ content: { color: '#fff' } }}
                            />
                        </Card>
                    </Col>
                    <Col span={6}>
                        <Card style={{ background: 'linear-gradient(135deg, #ff758c 0%, #ff7eb3 100%)', border: 'none' }}>
                            <Statistic
                                title={<Text style={{ color: 'rgba(255,255,255,0.8)' }}>Đã từ chối</Text>}
                                value={rejectedCount}
                                prefix={<CloseCircleOutlined />}
                                styles={{ content: { color: '#fff' } }}
                            />
                        </Card>
                    </Col>
                </Row>

                {/* Requests Table */}
                <Card
                    title={
                        <Space>
                            <Text style={{ fontSize: 18 }}>USB Requests</Text>
                            <Button icon={<ReloadOutlined />} onClick={fetchRequests} loading={loading}>
                                Làm mới
                            </Button>
                        </Space>
                    }
                    style={{ background: '#1a1a2e', border: '1px solid rgba(255,255,255,0.1)' }}
                    styles={{
                        header: { background: 'rgba(255,255,255,0.05)', border: 'none', color: '#fff' },
                        body: { padding: 0 }
                    }}
                >
                    <Table
                        columns={columns}
                        dataSource={requests}
                        rowKey="id"
                        loading={loading}
                        pagination={{ pageSize: 10 }}
                        style={{ background: 'transparent' }}
                        rowClassName={(record) => record.status === 'Pending' ? 'pending-row' : ''}
                    />
                </Card>
            </Content>

            {/* Approve Modal */}
            <Modal
                title={<><CheckCircleOutlined style={{ color: '#52c41a' }} /> Phê duyệt USB</>}
                open={approveModalVisible}
                onOk={handleApprove}
                onCancel={() => {
                    setApproveModalVisible(false);
                    setSelectedRequest(null);
                }}
                okText="CHO PHÉP"
                cancelText="Hủy"
                okButtonProps={{ loading: processingId === selectedRequest?.id }}
            >
                {selectedRequest && (
                    <Space direction="vertical" style={{ width: '100%' }}>
                        <Card size="small">
                            <p><strong>Thiết bị:</strong> {selectedRequest.deviceName}</p>
                            <p><strong>Serial:</strong> {selectedRequest.serialNumber}</p>
                            <p><strong>Máy:</strong> {selectedRequest.machineName}</p>
                            <p><strong>User:</strong> {selectedRequest.userId}</p>
                        </Card>
                        <Checkbox
                            checked={addToWhitelist}
                            onChange={(e) => setAddToWhitelist(e.target.checked)}
                        >
                            Thêm vào Whitelist (tự động cho phép lần sau)
                        </Checkbox>
                        <TextArea
                            placeholder="Ghi chú (không bắt buộc)"
                            value={notes}
                            onChange={(e) => setNotes(e.target.value)}
                            rows={2}
                        />
                    </Space>
                )}
            </Modal>

            {/* Reject Modal */}
            <Modal
                title={<><CloseCircleOutlined style={{ color: '#ff4d4f' }} /> Từ chối USB</>}
                open={rejectModalVisible}
                onOk={handleReject}
                onCancel={() => {
                    setRejectModalVisible(false);
                    setSelectedRequest(null);
                }}
                okText="CHẶN"
                okButtonProps={{ danger: true, loading: processingId === selectedRequest?.id }}
                cancelText="Hủy"
            >
                {selectedRequest && (
                    <Space direction="vertical" style={{ width: '100%' }}>
                        <Card size="small">
                            <p><strong>Thiết bị:</strong> {selectedRequest.deviceName}</p>
                            <p><strong>Serial:</strong> {selectedRequest.serialNumber}</p>
                            <p><strong>Máy:</strong> {selectedRequest.machineName}</p>
                        </Card>
                        <Checkbox
                            checked={ejectDevice}
                            onChange={(e) => setEjectDevice(e.target.checked)}
                        >
                            Eject thiết bị khỏi hệ thống
                        </Checkbox>
                        <TextArea
                            placeholder="Lý do từ chối (không bắt buộc)"
                            value={reason}
                            onChange={(e) => setReason(e.target.value)}
                            rows={2}
                        />
                    </Space>
                )}
            </Modal>

            <style>{`
        .ant-table {
          background: transparent !important;
        }
        .ant-table-thead > tr > th {
          background: rgba(255,255,255,0.05) !important;
          color: #fff !important;
          border-bottom: 1px solid rgba(255,255,255,0.1) !important;
        }
        .ant-table-tbody > tr > td {
          background: transparent !important;
          color: rgba(255,255,255,0.85) !important;
          border-bottom: 1px solid rgba(255,255,255,0.05) !important;
        }
        .ant-table-tbody > tr:hover > td {
          background: rgba(255,255,255,0.05) !important;
        }
        .pending-row > td {
          background: rgba(250, 173, 20, 0.1) !important;
        }
        .ant-pagination {
          color: #fff;
        }
        .ant-pagination .ant-pagination-item a {
          color: #fff;
        }
        .ant-pagination .ant-pagination-item-active {
          background: #1890ff;
          border-color: #1890ff;
        }
        .ant-empty-description {
          color: rgba(255,255,255,0.5);
        }
      `}</style>
        </Layout>
    );
};

export default DashboardPage;
