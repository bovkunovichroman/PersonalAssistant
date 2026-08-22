export type TaskStatus = 'Todo' | 'InProgress' | 'Done';

export type TaskPriority = 'Low' | 'Medium' | 'High' | 'Urgent';

/** Tabs of the list view. */
export type ViewFilter = 'all' | 'today' | 'upcoming' | 'pinned' | 'completed';

export type ViewMode = 'list' | 'kanban';

export type Language = 'ru' | 'en';

export type Theme = 'dark' | 'light';

export interface Tag {
  id: string;
  name: string;
  colorHex: string;
}

export interface Task {
  id: string;
  title: string;
  description: string | null;
  isPinned: boolean;
  status: TaskStatus;
  priority: TaskPriority;
  dueDate: string | null;
  sortOrder: number;
  completedAt: string | null;
  createdAt: string;
  updatedAt: string;
  tags: Tag[];
}

export interface SaveTaskPayload {
  title: string;
  description?: string | null;
  isPinned: boolean;
  status: TaskStatus;
  priority: TaskPriority;
  dueDate: string | null;
  tagIds: string[];
}

export interface TaskQuery {
  view?: ViewFilter;
  status?: TaskStatus;
  priority?: TaskPriority;
  search?: string;
  tagId?: string;
}

export const REMINDER_OFFSET_OPTIONS = [30, 15, 5, 0] as const;

export interface Settings {
  language: Language;
  theme: Theme;
  autoLockMinutes: number;
  /** IANA zone id, e.g. "Europe/Moscow" - what the Telegram bot formats due dates in. */
  timeZoneId: string;
  telegramNotificationsEnabled: boolean;
  telegramReminderOffsetsMinutes: number[];
  telegramBotConfigured: boolean;
  telegramBotUsername: string | null;
  telegramChatLinked: boolean;
}

export interface TelegramLinkStart {
  code: string;
  botUsername: string;
  expiresAt: string;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  settings: Settings;
}

export const TASK_STATUSES: TaskStatus[] = ['Todo', 'InProgress', 'Done'];

export const TASK_PRIORITIES: TaskPriority[] = ['Low', 'Medium', 'High', 'Urgent'];
