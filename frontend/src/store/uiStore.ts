import { create } from 'zustand';
import type { Task, TaskStatus, Theme, ViewFilter, ViewMode } from '@/types';

const VIEW_MODE_KEY = 'planner.viewMode';
const THEME_KEY = 'planner.theme';

function readStored<T extends string>(key: string, fallback: T, allowed: readonly T[]): T {
  try {
    const value = localStorage.getItem(key) as T | null;
    return value && allowed.includes(value) ? value : fallback;
  } catch {
    return fallback;
  }
}

interface EditorState {
  open: boolean;
  /** null means "create new task". */
  task: Task | null;
  presetStatus: TaskStatus;
}

interface UiState {
  viewMode: ViewMode;
  filter: ViewFilter;
  search: string;
  tagFilter: string | null;
  theme: Theme;
  editor: EditorState;
  settingsOpen: boolean;

  setViewMode: (mode: ViewMode) => void;
  setFilter: (filter: ViewFilter) => void;
  setSearch: (search: string) => void;
  setTagFilter: (tagId: string | null) => void;
  setTheme: (theme: Theme) => void;
  openEditor: (task?: Task | null, presetStatus?: TaskStatus) => void;
  closeEditor: () => void;
  setSettingsOpen: (open: boolean) => void;
}

export const useUiStore = create<UiState>((set) => ({
  viewMode: readStored<ViewMode>(VIEW_MODE_KEY, 'list', ['list', 'kanban']),
  filter: 'all',
  search: '',
  tagFilter: null,
  theme: readStored<Theme>(THEME_KEY, 'dark', ['dark', 'light']),
  editor: { open: false, task: null, presetStatus: 'Todo' },
  settingsOpen: false,

  setViewMode: (viewMode) => {
    try {
      localStorage.setItem(VIEW_MODE_KEY, viewMode);
    } catch {
      // ignored
    }
    set({ viewMode });
  },

  setFilter: (filter) => set({ filter }),

  setSearch: (search) => set({ search }),

  setTagFilter: (tagFilter) => set({ tagFilter }),

  setTheme: (theme) => {
    try {
      localStorage.setItem(THEME_KEY, theme);
    } catch {
      // ignored
    }
    set({ theme });
  },

  openEditor: (task = null, presetStatus = 'Todo') =>
    set({ editor: { open: true, task, presetStatus: task?.status ?? presetStatus } }),

  closeEditor: () => set((state) => ({ editor: { ...state.editor, open: false } })),

  setSettingsOpen: (settingsOpen) => set({ settingsOpen }),
}));
