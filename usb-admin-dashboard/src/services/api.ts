import axios from 'axios';

const getBaseUrl = () => {
  if (import.meta.env.VITE_API_URL) {
    return import.meta.env.VITE_API_URL;
  }
  return '/api';
};

const API_BASE_URL = getBaseUrl();

// Create axios instance
const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Add token to requests
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// Response interceptor for handling auth errors
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('token');
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);

// Types
export interface UsbRequest {
  id: string;
  deviceId: string;
  serialNumber: string;
  deviceName: string;
  vendorId?: string;
  productId?: string;
  userId: string;
  machineName: string;
  ipAddress?: string;
  status: 'Pending' | 'Approved' | 'Rejected';
  requestedAt: string;
  processedAt?: string;
  processedBy?: string;
  notes?: string;
}

export interface WhitelistEntry {
  id: string;
  userId: string;
  serialNumber: string;
  deviceName: string;
  addedAt: string;
  addedBy: string;
  isActive: boolean;
}

export interface AuditLog {
  id: string;
  action: string;
  details?: string;
  userId?: string;
  machineName?: string;
  performedBy?: string;
  timestamp: string;
  relatedRequestId?: string;
}

export interface LoginResponse {
  token: string;
}

export interface Agent {
  agentId: string;
  machineName: string;
  status: string;
  ipAddress?: string;
  osVersion?: string;
  agentVersion?: string;
  lastHeartbeat?: string;
}

// Auth APIs
export const authApi = {
  login: async (username: string, password: string): Promise<LoginResponse> => {
    const response = await api.post('/auth/login', { username, password });
    return response.data;
  },

  register: async (username: string, password: string, role: string = 'Admin'): Promise<any> => {
    const response = await api.post('/auth/register', { username, password, role });
    return response.data;
  },

  renew: async (): Promise<LoginResponse> => {
    const response = await api.post('/auth/renew');
    return response.data;
  },
};

// USB APIs
export const usbApi = {
  getRequests: async (status?: string): Promise<UsbRequest[]> => {
    // Backend API is /api/usb/requests/pending for pending items
    // If status is specific, we might support it later, but for now map correctly
    const endpoint = '/usb/requests/pending';
    const response = await api.get(endpoint);
    return response.data;
  },

  getRequest: async (id: string): Promise<UsbRequest> => {
    // Not implemented in backend yet, but kept for future
    const response = await api.get(`/usb/requests/${id}`);
    return response.data;
  },

  approveRequest: async (id: string, addToWhitelist: boolean = false, notes?: string): Promise<any> => {
    // Backend: POST /api/usb/requests/{requestId}/approve
    // Body: { durationHours, message, notes }
    // We map addToWhitelist logic to duration (permanent vs temp) if needed, 
    // or backend handles whitelist separately.
    // Based on backend code: ApproveRequestDto { DurationHours, Message, Notes }
    // It also adds to whitelist automatically.

    // If addToWhitelist is true -> DurationHours = null (permanent)
    // If false -> maybe temp access? For now let's assume permanent if approved.

    const body = {
      durationHours: null, // Permanent
      notes: notes,
      message: 'Approved via Dashboard'
    };

    const response = await api.post(`/usb/requests/${id}/approve`, body);
    return response.data;
  },

  rejectRequest: async (id: string, reason?: string, ejectDevice: boolean = true): Promise<any> => {
    // Backend: POST /api/usb/requests/{requestId}/reject
    // Body: { reason, message, ejectDevice }

    const body = {
      reason: reason,
      message: 'Rejected by Admin',
      ejectDevice: ejectDevice
    };

    const response = await api.post(`/usb/requests/${id}/reject`, body);
    return response.data;
  },

  getWhitelist: async (userId: string): Promise<WhitelistEntry[]> => {
    const response = await api.get(`/usb/whitelist/${userId}`);
    return response.data;
  },

  addToWhitelist: async (userId: string, serialNumber: string, deviceName: string): Promise<WhitelistEntry> => {
    const response = await api.post('/usb/whitelist', { userId, serialNumber, deviceName });
    return response.data;
  },

  removeFromWhitelist: async (id: string): Promise<any> => {
    const response = await api.delete(`/usb/whitelist/${id}`);
    return response.data;
  },

  getLogs: async (limit: number = 100): Promise<AuditLog[]> => {
    const response = await api.get('/usb/logs', { params: { limit } });
    return response.data;
  },
};

export const agentApi = {
  getAllAgents: async (): Promise<Agent[]> => {
    const response = await api.get('/agents');
    return response.data;
  },

  getAgent: async (agentId: string): Promise<Agent> => {
    const response = await api.get(`/agents/${agentId}`);
    return response.data;
  }
};

export default api;
