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

export interface Settings {
  language: Language;
  theme: Theme;
  autoLockMinutes: number;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  settings: Settings;
}

export const TASK_STATUSES: TaskStatus[] = ['Todo', 'InProgress', 'Done'];

export const TASK_PRIORITIES: TaskPriority[] = ['Low', 'Medium', 'High', 'Urgent'];
