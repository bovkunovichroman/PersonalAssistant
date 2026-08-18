import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { tasksApi } from '@/api/endpoints';
import type { SaveTaskPayload, Task, TaskQuery, TaskStatus } from '@/types';

const TASKS_KEY = ['tasks'] as const;

export const taskKeys = {
  all: TASKS_KEY,
  list: (query: TaskQuery) => [...TASKS_KEY, query] as const,
};

export function useTasksQuery(query: TaskQuery) {
  return useQuery({
    queryKey: taskKeys.list(query),
    queryFn: () => tasksApi.list(query),
    placeholderData: keepPreviousData,
    staleTime: 10_000,
  });
}

type TaskSnapshot = Array<[readonly unknown[], Task[] | undefined]>;

/** Applies a patch to every cached task list and returns the snapshots for rollback. */
function useOptimisticTaskPatch() {
  const queryClient = useQueryClient();

  const patch = async (id: string, apply: (task: Task) => Task): Promise<TaskSnapshot> => {
    await queryClient.cancelQueries({ queryKey: TASKS_KEY });
    const previous = queryClient.getQueriesData<Task[]>({ queryKey: TASKS_KEY }) as TaskSnapshot;

    queryClient.setQueriesData<Task[]>({ queryKey: TASKS_KEY }, (old) =>
      old?.map((task) => (task.id === id ? apply(task) : task)),
    );

    return previous;
  };

  const rollback = (previous: TaskSnapshot) => {
    previous.forEach(([key, data]) => queryClient.setQueryData(key, data));
  };

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: TASKS_KEY });
  };

  return { patch, rollback, invalidate };
}

export function useCreateTask() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: SaveTaskPayload) => tasksApi.create(payload),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: TASKS_KEY }),
  });
}

export function useUpdateTask() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: SaveTaskPayload }) => tasksApi.update(id, payload),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: TASKS_KEY }),
  });
}

export function useUpdateTaskStatus() {
  const { patch, rollback, invalidate } = useOptimisticTaskPatch();

  return useMutation({
    mutationFn: ({ id, status, sortOrder }: { id: string; status: TaskStatus; sortOrder?: number }) =>
      tasksApi.updateStatus(id, status, sortOrder),
    onMutate: async ({ id, status, sortOrder }) => {
      const previous = await patch(id, (task) => ({
        ...task,
        status,
        sortOrder: sortOrder ?? task.sortOrder,
        completedAt: status === 'Done' ? (task.completedAt ?? new Date().toISOString()) : null,
      }));
      return { previous };
    },
    onError: (_error, _variables, context) => {
      if (context?.previous) rollback(context.previous);
    },
    onSettled: () => invalidate(),
  });
}

export function useTogglePin() {
  const { patch, rollback, invalidate } = useOptimisticTaskPatch();

  return useMutation({
    mutationFn: (id: string) => tasksApi.togglePin(id),
    onMutate: async (id) => {
      const previous = await patch(id, (task) => ({ ...task, isPinned: !task.isPinned }));
      return { previous };
    },
    onError: (_error, _variables, context) => {
      if (context?.previous) rollback(context.previous);
    },
    onSettled: () => invalidate(),
  });
}

export function useDuplicateTask() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => tasksApi.duplicate(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: TASKS_KEY }),
  });
}

export function useDeleteTask() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => tasksApi.remove(id),
    onMutate: async (id) => {
      await queryClient.cancelQueries({ queryKey: TASKS_KEY });
      const previous = queryClient.getQueriesData<Task[]>({ queryKey: TASKS_KEY });
      queryClient.setQueriesData<Task[]>({ queryKey: TASKS_KEY }, (old) => old?.filter((task) => task.id !== id));
      return { previous };
    },
    onError: (_error, _variables, context) => {
      context?.previous.forEach(([key, data]) => queryClient.setQueryData(key, data));
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: TASKS_KEY }),
  });
}
