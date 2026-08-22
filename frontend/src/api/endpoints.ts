import { apiRequest } from './client';
import type {
  AuthResponse,
  SaveTaskPayload,
  Settings,
  Tag,
  Task,
  TaskQuery,
  TaskStatus,
  TelegramLinkStart,
} from '@/types';

// ---------------------------------------------------------------- auth
export const authApi = {
  status: () => apiRequest<{ isConfigured: boolean }>('/auth/status', { skipAuthRedirect: true }),

  setup: (pin: string) =>
    apiRequest<AuthResponse>('/auth/setup', { method: 'POST', body: { pin }, skipAuthRedirect: true }),

  login: (pin: string) =>
    apiRequest<AuthResponse>('/auth/login', { method: 'POST', body: { pin }, skipAuthRedirect: true }),

  changePin: (currentPin: string, newPin: string) =>
    apiRequest<AuthResponse>('/auth/change-pin', {
      method: 'POST',
      body: { currentPin, newPin },
      skipAuthRedirect: true,
    }),
};

// ---------------------------------------------------------------- tasks
export const tasksApi = {
  list: (query: TaskQuery) =>
    apiRequest<Task[]>('/tasks', {
      query: {
        view: query.view,
        status: query.status,
        priority: query.priority,
        search: query.search,
        tagId: query.tagId,
        // Server-side "today"/"upcoming" buckets follow the local calendar day.
        tzOffsetMinutes: -new Date().getTimezoneOffset(),
      },
    }),

  create: (payload: SaveTaskPayload) => apiRequest<Task>('/tasks', { method: 'POST', body: payload }),

  update: (id: string, payload: SaveTaskPayload) =>
    apiRequest<Task>(`/tasks/${id}`, { method: 'PUT', body: payload }),

  updateStatus: (id: string, status: TaskStatus, sortOrder?: number) =>
    apiRequest<Task>(`/tasks/${id}/status`, { method: 'PATCH', body: { status, sortOrder } }),

  togglePin: (id: string) => apiRequest<Task>(`/tasks/${id}/pin`, { method: 'PATCH' }),

  duplicate: (id: string) => apiRequest<Task>(`/tasks/${id}/duplicate`, { method: 'POST' }),

  remove: (id: string) => apiRequest<void>(`/tasks/${id}`, { method: 'DELETE' }),
};

// ---------------------------------------------------------------- tags
export const tagsApi = {
  list: () => apiRequest<Tag[]>('/tags'),

  create: (name: string, colorHex: string) =>
    apiRequest<Tag>('/tags', { method: 'POST', body: { name, colorHex } }),

  update: (id: string, name: string, colorHex: string) =>
    apiRequest<Tag>(`/tags/${id}`, { method: 'PUT', body: { name, colorHex } }),

  remove: (id: string) => apiRequest<void>(`/tags/${id}`, { method: 'DELETE' }),
};

// ---------------------------------------------------------------- settings
export const settingsApi = {
  get: () => apiRequest<Settings>('/settings'),

  update: (payload: Partial<Settings>) => apiRequest<Settings>('/settings', { method: 'PUT', body: payload }),
};

// ---------------------------------------------------------------- telegram
export const telegramApi = {
  setBotToken: (botToken: string) =>
    apiRequest<{ botUsername: string }>('/settings/telegram/bot-token', { method: 'POST', body: { botToken } }),

  startLink: () => apiRequest<TelegramLinkStart>('/settings/telegram/link/start', { method: 'POST' }),

  linkStatus: () => apiRequest<{ linked: boolean }>('/settings/telegram/link/status'),

  unlink: () => apiRequest<void>('/settings/telegram/unlink', { method: 'POST' }),

  sendTest: () => apiRequest<void>('/settings/telegram/test', { method: 'POST' }),
};
