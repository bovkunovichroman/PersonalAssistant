import { useState } from 'react';
import { BottomNav } from './BottomNav';
import { FilterTabs } from './FilterTabs';
import { Header } from './Header';
import { KanbanBoard } from '@/components/kanban/KanbanBoard';
import { SettingsSheet } from '@/components/settings/SettingsSheet';
import { TaskActionsSheet } from '@/components/tasks/TaskActionsSheet';
import { TaskEditorDrawer } from '@/components/tasks/TaskEditorDrawer';
import { TaskList } from '@/components/tasks/TaskList';
import { useDebouncedValue } from '@/hooks/useDebouncedValue';
import { useTasksQuery, useUpdateTaskStatus } from '@/hooks/useTasks';
import { useUiStore } from '@/store/uiStore';
import type { Task, TaskStatus } from '@/types';

export function AppShell() {
  const viewMode = useUiStore((state) => state.viewMode);
  const filter = useUiStore((state) => state.filter);
  const search = useUiStore((state) => state.search);
  const tagFilter = useUiStore((state) => state.tagFilter);
  const openEditor = useUiStore((state) => state.openEditor);

  const debouncedSearch = useDebouncedValue(search, 250);
  const [actionsTask, setActionsTask] = useState<Task | null>(null);

  const updateStatus = useUpdateTaskStatus();

  const tasksQuery = useTasksQuery({
    // The Kanban board always shows every column, so it ignores the list tabs.
    view: viewMode === 'kanban' ? 'all' : filter,
    search: debouncedSearch.trim() || undefined,
    tagId: tagFilter ?? undefined,
  });

  const tasks = tasksQuery.data ?? [];

  const toggleDone = (task: Task) => {
    updateStatus.mutate({ id: task.id, status: task.status === 'Done' ? 'Todo' : 'Done' });
  };

  const addInColumn = (status: TaskStatus) => openEditor(null, status);

  return (
    <div className="flex h-[100dvh] flex-col bg-app">
      <Header />
      <FilterTabs showStatusFilters={viewMode === 'list'} />

      <main className="min-h-0 flex-1 overflow-y-auto">
        <div className="mx-auto h-full max-w-5xl sm:px-4 sm:py-3">
          {viewMode === 'list' ? (
            <TaskList
              tasks={tasks}
              loading={tasksQuery.isFetching}
              error={tasksQuery.isError}
              filter={filter}
              searching={debouncedSearch.trim().length > 0}
              onToggleDone={toggleDone}
              onOpen={(task) => openEditor(task)}
              onActions={setActionsTask}
              onRetry={() => void tasksQuery.refetch()}
            />
          ) : (
            <KanbanBoard
              tasks={tasks}
              onOpen={(task) => openEditor(task)}
              onActions={setActionsTask}
              onAdd={addInColumn}
            />
          )}
        </div>
      </main>

      {/* Desktop "new task" button; phones use the bottom-bar FAB. */}
      <button
        type="button"
        onClick={() => openEditor(null)}
        className="fixed bottom-6 right-6 hidden h-14 w-14 items-center justify-center rounded-full bg-accent
                   text-3xl leading-none text-white shadow-lg transition active:scale-98 hover:bg-accent-hover sm:flex"
        aria-label="+"
      >
        +
      </button>

      <BottomNav />

      <TaskEditorDrawer />
      <TaskActionsSheet task={actionsTask} onClose={() => setActionsTask(null)} />
      <SettingsSheet />
    </div>
  );
}
