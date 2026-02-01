// ═══════════════════════════════════════════════════════════════════════════
// CHAT API SERVICE - Communication with Chat Backend
// src/services/chatApi.ts
// ═══════════════════════════════════════════════════════════════════════════

import axios from 'axios';

// Create separate axios instance for Chat (no Dashboard auth interceptor)
const getBaseUrl = () => {
    if (import.meta.env.VITE_API_URL) {
        return import.meta.env.VITE_API_URL;
    }
    const hostname = window.location.hostname;
    const protocol = window.location.protocol;
    // Use port 5001 for HTTPS, 5000 for HTTP
    const port = protocol === 'https:' ? 5001 : 5000;
    return `${protocol}//${hostname}:${port}/api`;
};

const chatApiClient = axios.create({
    baseURL: getBaseUrl(),
    headers: {
        'Content-Type': 'application/json',
    },
});

// Add token to requests (Admin Dashboard Auth)
chatApiClient.interceptors.request.use((config) => {
    const token = localStorage.getItem('token');
    if (token) {
        config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
});

// Chat-specific response interceptor (redirect to chat login, not dashboard login)
chatApiClient.interceptors.response.use(
    (response) => response,
    (error) => {
        if (error.response?.status === 401) {
            // Only redirect to chat login if we're in chat context
            if (window.location.pathname.startsWith('/chat')) {
                localStorage.removeItem('chatUser');
                localStorage.removeItem('chatUserId');
                localStorage.removeItem('chatUsername');
                localStorage.removeItem('chatUserRole');
                window.location.href = '/chat/login';
            }
        }
        return Promise.reject(error);
    }
);

export interface ChatUser {
    id: string;
    username: string;
    fullName: string;
    role: string;
    isOnline: boolean;
    lastSeen?: string;
    linkedAgentId?: string;
    faceDescriptor?: string;
    publicKey?: string;
}

export interface Agent {
    agentId: string;
    machineName: string;
    status: string;
    ipAddress?: string;
}

export interface ChatMessage {
    id: string;
    conversationId: string;
    senderId: string;
    content: string;
    type: string;
    timestamp: string;
    isRead: boolean;
    isDeleted: boolean;
}

export interface Conversation {
    id: string;
    name: string;
    type: string;
    participants: string[];
    createdAt: string;
    lastMessageAt: string;
}

export interface ChatAuditLog {
    id: string;
    eventType: string;
    userId: string;
    targetUserId?: string;
    details?: string;
    timestamp: string;
    linkedAgentId?: string;
    agentStatus?: string;
}

export const chatApi = {
    // User APIs
    registerUser: async (username: string, password: string, fullName: string, linkedAgentId?: string, role?: string) => {
        const response = await chatApiClient.post('/chat/users/register', {
            username,
            password,
            fullName,
            linkedAgentId,
            role
        });
        return response.data;
    },

    updateUser: async (userId: string, data: { fullName?: string, role?: string, linkedAgentId?: string, publicKey?: string }) => {
        const response = await chatApiClient.put(`/chat/users/${userId}`, data);
        return response.data;
    },

    deleteUser: async (userId: string) => {
        const response = await chatApiClient.delete(`/chat/users/${userId}`);
        return response.data;
    },

    authenticateUser: async (username: string, password: string) => {
        const response = await chatApiClient.post('/chat/users/authenticate', {
            username,
            password
        });
        return response.data;
    },

    registerFace: async (userId: string, faceDescriptor: string) => {
        const response = await chatApiClient.post('/chat/users/face-register', { userId, faceDescriptor });
        return response.data;
    },

    loginWithFace: async (faceDescriptor: string) => {
        const response = await chatApiClient.post('/chat/users/face-login', { faceDescriptor });
        return response.data;
    },

    getAllUsers: async (): Promise<ChatUser[]> => {
        const response = await chatApiClient.get('/chat/users');
        return response.data;
    },

    getUser: async (userId: string): Promise<ChatUser> => {
        const response = await chatApiClient.get(`/chat/users/${userId}`);
        return response.data;
    },

    getAllAgents: async (): Promise<Agent[]> => {
        const response = await chatApiClient.get('/agents');
        return response.data;
    },

    // Conversation APIs
    createConversation: async (participantIds: string[], type?: string, name?: string): Promise<Conversation> => {
        const response = await chatApiClient.post('/chat/conversations', {
            participantIds,
            type,
            name
        });
        return response.data;
    },

    getUserConversations: async (userId: string): Promise<Conversation[]> => {
        const response = await chatApiClient.get(`/chat/conversations/user/${userId}`);
        return response.data;
    },

    getConversation: async (conversationId: string): Promise<Conversation> => {
        const response = await chatApiClient.get(`/chat/conversations/${conversationId}`);
        return response.data;
    },

    // Message APIs
    getConversationMessages: async (conversationId: string, limit: number = 50): Promise<ChatMessage[]> => {
        const response = await chatApiClient.get(`/chat/conversations/${conversationId}/messages`, {
            params: { limit }
        });
        return response.data;
    },

    sendMessage: async (senderId: string, conversationId: string, content: string, type: string = 'Text'): Promise<ChatMessage> => {
        const response = await chatApiClient.post('/chat/messages/send', {
            senderId,
            conversationId,
            content,
            type
        });
        return response.data;
    },

    // Video Room API
    createRoom: async (hostUserId: string): Promise<{ code: string }> => {
        const response = await chatApiClient.post('/video/create', { hostUserId });
        return response.data;
    },

    joinRoom: async (roomCode: string, userId: string): Promise<any> => {
        const response = await chatApiClient.post('/video/join', { roomCode, userId });
        return response.data;
    },

    // Audit Logs
    getAuditLogs: async (limit: number = 100): Promise<ChatAuditLog[]> => {
        const response = await chatApiClient.get('/chat/audit-logs', {
            params: { limit }
        });
        return response.data;
    },

    // Feed
    uploadImage: async (file: File) => {
        const formData = new FormData();
        formData.append('file', file);
        const response = await chatApiClient.post('/chat/upload', formData, {
            headers: { 'Content-Type': 'multipart/form-data' }
        });
        return response.data.url;
    },

    createPost: async (content: string, imageUrl?: string) => {
        const response = await chatApiClient.post('/chat/posts', { content, imageUrl });
        return response.data;
    },

    getPosts: async (): Promise<FeedPost[]> => {
        const response = await chatApiClient.get('/chat/posts');
        return response.data;
    }
};

export interface FeedPost {
    id: string;
    content: string;
    imageUrl?: string;
    authorId: string;
    authorName: string;
    authorAvatar?: string;
    createdAt: string;
    likes: number;
    comments: number;
}
