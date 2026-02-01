import React, { useState, useEffect } from 'react';
import { Table, Button, Modal, Form, Input, Card, Space, message, Image, Avatar, Typography, Upload } from 'antd';
import { PlusOutlined, ReloadOutlined, UserOutlined, LikeOutlined, MessageOutlined, UploadOutlined } from '@ant-design/icons';
import { chatApi, type FeedPost } from '../services/chatApi';

const { TextArea } = Input;
const { Text } = Typography;

const PostsPage: React.FC = () => {
    const [posts, setPosts] = useState<FeedPost[]>([]);
    const [loading, setLoading] = useState(false);
    const [modalVisible, setModalVisible] = useState(false);
    const [submitting, setSubmitting] = useState(false);
    const [form] = Form.useForm();
    const [messageApi, contextHolder] = message.useMessage();

    useEffect(() => {
        loadPosts();
    }, []);

    const loadPosts = async () => {
        setLoading(true);
        try {
            const data = await chatApi.getPosts();
            setPosts(data);
        } catch (error) {
            console.error('Failed to load posts', error);
            messageApi.error('Không thể tải bài viết');
        } finally {
            setLoading(false);
        }
    };

    const handleCreatePost = async () => {
        try {
            const values = await form.validateFields();
            setSubmitting(true);

            await chatApi.createPost(values.content, values.imageUrl);

            messageApi.success('Đăng bài thành công!');
            setModalVisible(false);
            form.resetFields();
            loadPosts(); // Reload list
        } catch (error) {
            console.error('Create post error', error);
            messageApi.error('Đăng bài thất bại');
        } finally {
            setSubmitting(false);
        }
    };

    const columns = [
        {
            title: 'Tác giả',
            key: 'author',
            width: 150,
            render: (text: any, record: FeedPost) => (
                <Space>
                    <Avatar icon={<UserOutlined />} src={record.authorAvatar} />
                    <Text strong>{record.authorName}</Text>
                </Space>
            )
        },
        {
            title: 'Nội dung',
            dataIndex: 'content',
            key: 'content',
            render: (text: string) => (
                <Text ellipsis={{ tooltip: text }} style={{ maxWidth: 300 }}>
                    {text}
                </Text>
            )
        },
        {
            title: 'Hình ảnh',
            dataIndex: 'imageUrl',
            key: 'imageUrl',
            width: 100,
            render: (url: string) => url ? <Image src={url} width={80} style={{ borderRadius: 4 }} /> : '-'
        },
        {
            title: 'Tương tác',
            key: 'stats',
            width: 150,
            render: (text: any, record: FeedPost) => (
                <Space size="middle" style={{ color: '#888' }}>
                    <span><LikeOutlined /> {record.likes}</span>
                    <span><MessageOutlined /> {record.comments}</span>
                </Space>
            )
        },
        {
            title: 'Ngày đăng',
            dataIndex: 'createdAt',
            key: 'createdAt',
            width: 180,
            render: (date: string) => new Date(date).toLocaleString('vi-VN')
        }
    ];

    return (
        <div style={{ padding: 24 }}>
            {/* Context Holder for messages */}
            {contextHolder}

            <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 24 }}>
                <Typography.Title level={2} style={{ margin: 0 }}>Quản lý Bài viết</Typography.Title>
                <Space>
                    <Button icon={<ReloadOutlined />} onClick={loadPosts}>Tải lại</Button>
                    <Button type="primary" icon={<PlusOutlined />} onClick={() => setModalVisible(true)}>
                        Tạo bài viết mới
                    </Button>
                </Space>
            </div>

            <Table
                columns={columns}
                dataSource={posts}
                rowKey="id"
                loading={loading}
                pagination={{ pageSize: 10 }}
            />

            <Modal
                title="Tạo bài viết mới"
                open={modalVisible}
                onCancel={() => setModalVisible(false)}
                footer={[
                    <Button key="cancel" onClick={() => setModalVisible(false)}>Hủy</Button>,
                    <Button key="submit" type="primary" loading={submitting} onClick={handleCreatePost}>
                        Đăng bài
                    </Button>
                ]}
            >
                <Form form={form} layout="vertical">
                    <Form.Item
                        name="content"
                        label="Nội dung bài viết"
                        rules={[{ required: true, message: 'Vui lòng nhập nội dung' }]}
                    >
                        <TextArea rows={4} placeholder="Bạn đang nghĩ gì?" />
                    </Form.Item>

                    <Form.Item
                        label="Hình ảnh đính kèm"
                    >
                        <Upload
                            customRequest={async ({ file, onSuccess, onError }) => {
                                try {
                                    const url = await chatApi.uploadImage(file as File);
                                    // Construct full URL for preview if needed, but backend returns relative
                                    // For display, we need base URL if not absolute. 
                                    // Let's assume relative URL is fine if backend is same origin or handled.
                                    // Actually, we need to pass the FULL URL or RELATIVE URL to the post.
                                    // If backend returns '/uploads/x.jpg', we might need to prepend backend host if different.
                                    // But frontend proxies or simply stores the string.

                                    // Important: Get base URL from chatApi logic if possible, or just assume logic.
                                    // For now, let's prepend backend URL if it starts with /.
                                    const hostname = window.location.hostname;
                                    const protocol = window.location.protocol;
                                    const port = protocol === 'https:' ? 5001 : 5000;
                                    const fullUrl = `${protocol}//${hostname}:${port}${url}`;

                                    form.setFieldValue('imageUrl', fullUrl);
                                    onSuccess?.(fullUrl);
                                    messageApi.success('Tải ảnh lên thành công');
                                } catch (err) {
                                    console.error(err);
                                    onError?.(err as Error);
                                    messageApi.error('Tải ảnh thất bại');
                                }
                            }}
                            showUploadList={false}
                        >
                            <Button icon={<UploadOutlined />}>Tải ảnh lên từ máy</Button>
                        </Upload>
                    </Form.Item>

                    {/* Hidden input to store the actual URL */}
                    <Form.Item name="imageUrl" hidden>
                        <Input />
                    </Form.Item>

                    {/* Preview */}
                    <Form.Item shouldUpdate={(prev, curr) => prev.imageUrl !== curr.imageUrl}>
                        {() => {
                            const url = form.getFieldValue('imageUrl');
                            return url ? (
                                <div style={{ marginTop: 10 }}>
                                    <Image src={url} height={150} style={{ borderRadius: 8, objectFit: 'cover' }} />
                                    <Button
                                        type="text"
                                        danger
                                        onClick={() => form.setFieldValue('imageUrl', '')}
                                    >
                                        Xóa ảnh
                                    </Button>
                                </div>
                            ) : null;
                        }}
                    </Form.Item>
                </Form>
            </Modal>
        </div>
    );
};

export default PostsPage;
