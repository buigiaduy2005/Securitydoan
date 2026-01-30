import React, { useEffect, useState } from 'react';
import { Card, Avatar, Typography, Space, Button, Tag, Modal, Input, message } from 'antd';
import { LikeOutlined, CommentOutlined, ShareAltOutlined, SafetyCertificateOutlined, PictureOutlined, SendOutlined, UserOutlined } from '@ant-design/icons';
import { chatApi, type FeedPost } from '../services/chatApi';

const { Text, Paragraph } = Typography;
const { TextArea } = Input;

const Feed: React.FC = () => {
    const [posts, setPosts] = useState<FeedPost[]>([]);
    // const [loading, setLoading] = useState(false); // Removed unused loading state
    const [isModalVisible, setIsModalVisible] = useState(false);
    const [newPostContent, setNewPostContent] = useState('');
    const [newPostImage, setNewPostImage] = useState('');
    const [posting, setPosting] = useState(false);

    const isAdmin = localStorage.getItem('chatUserRole') === 'Admin';

    useEffect(() => {
        loadPosts();
    }, []);

    const loadPosts = async () => {
        try {
            // setLoading(true);
            const data = await chatApi.getPosts();
            setPosts(data);
        } catch (error) {
            console.error('Failed to load posts', error);
        } finally {
            // setLoading(false);
        }
    };

    const handleCreatePost = async () => {
        if (!newPostContent.trim()) return;

        try {
            setPosting(true);
            await chatApi.createPost(newPostContent, newPostImage || undefined);
            message.success('Post created successfully');
            setIsModalVisible(false);
            setNewPostContent('');
            setNewPostImage('');
            loadPosts(); // Reload feed
        } catch (error) {
            message.error('Failed to create post');
        } finally {
            setPosting(false);
        }
    };

    return (
        <div style={{ maxWidth: 600, margin: '0 auto', padding: '20px 0', paddingBottom: 100 }}>
            {isAdmin && (
                <Card style={{ marginBottom: 16, background: '#1f1f1f', borderColor: '#303030' }}>
                    <Space>
                        <Avatar size="large" icon={<SafetyCertificateOutlined />} style={{ backgroundColor: '#1890ff' }} />
                        <Button
                            type="text"
                            onClick={() => setIsModalVisible(true)}
                            style={{ color: '#aaa', width: 400, textAlign: 'left', background: '#2a2a2a', borderRadius: 20, paddingLeft: 15 }}
                        >
                            What's on your mind, Admin?
                        </Button>
                    </Space>
                </Card>
            )}

            {posts.map(post => (
                <Card
                    key={post.id}
                    style={{ marginBottom: 16, background: '#1f1f1f', borderColor: '#303030' }}
                    styles={{ body: { padding: '12px 16px' } }}
                >
                    <div style={{ display: 'flex', marginBottom: 12 }}>
                        <Avatar
                            icon={post.authorName === 'Admin System' ? <SafetyCertificateOutlined /> : <UserOutlined />}
                            style={{ backgroundColor: post.authorName === 'Admin System' ? '#1890ff' : '#87d068' }}
                        />
                        <div style={{ marginLeft: 12 }}>
                            <Text strong style={{ color: '#fff', fontSize: 15 }}>{post.authorName}</Text>
                            {post.authorName === 'Admin System' && <Tag color="blue" style={{ marginLeft: 8, fontSize: 10 }}>OFFICIAL</Tag>}
                            <div style={{ lineHeight: 1 }}>
                                <Text type="secondary" style={{ fontSize: 12 }}>{new Date(post.createdAt).toLocaleString()}</Text>
                            </div>
                        </div>
                    </div>

                    <Paragraph style={{ color: '#ddd', fontSize: 14 }}>
                        {post.content}
                    </Paragraph>

                    {post.imageUrl && (
                        <div style={{ margin: '-12px -16px 12px -16px' }}>
                            <img src={post.imageUrl} alt="Post content" style={{ width: '100%', maxHeight: 400, objectFit: 'cover' }} />
                        </div>
                    )}

                    <div style={{ borderTop: '1px solid #303030', paddingTop: 8, marginTop: 8, display: 'flex', justifyContent: 'space-around' }}>
                        <Button type="text" icon={<LikeOutlined />} style={{ color: '#aaa' }}>Like ({post.likes})</Button>
                        <Button type="text" icon={<CommentOutlined />} style={{ color: '#aaa' }}>Comment ({post.comments})</Button>
                        <Button type="text" icon={<ShareAltOutlined />} style={{ color: '#aaa' }}>Share</Button>
                    </div>
                </Card>
            ))}

            <Modal
                title="Create New Post"
                open={isModalVisible}
                onCancel={() => setIsModalVisible(false)}
                footer={[
                    <Button key="cancel" onClick={() => setIsModalVisible(false)}>Cancel</Button>,
                    <Button key="submit" type="primary" icon={<SendOutlined />} loading={posting} onClick={handleCreatePost}>Post</Button>
                ]}
            >
                <TextArea
                    rows={4}
                    placeholder="Write something..."
                    value={newPostContent}
                    onChange={(e) => setNewPostContent(e.target.value)}
                    style={{ marginBottom: 16 }}
                />
                <Input
                    prefix={<PictureOutlined />}
                    placeholder="Image URL (optional)"
                    value={newPostImage}
                    onChange={(e) => setNewPostImage(e.target.value)}
                />
            </Modal>
        </div>
    );
};

export default Feed;
