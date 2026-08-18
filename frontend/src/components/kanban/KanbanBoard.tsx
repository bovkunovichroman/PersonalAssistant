import { useMemo, useState } from 'react';
import {
  DndContext,
  DragOverlay,
  KeyboardSensor,
  PointerSensor,
  TouchSensor,
  closestCorners,
  useSensor,
  useSensors,
  type DragEndEvent,
  type DragStartEvent,
} from '@dnd-kit/core';
import { sortableKeyboardCoordinates } from '@dnd-kit/sortable';
import { KanbanCardPreview } from './KanbanCard';
import { KanbanColumn } from './KanbanColumn';
import { useUpdateTaskStatus } from '@/hooks/useTasks';
import { haptic } from '@/lib/haptics';
import { TASK_STATUSES, type Task, type TaskStatus } from '@/types';

interface KanbanBoardProps {
  tasks: Task[];
  onOpen: (task: Task) => void;
  onActions: (task: Task) => void;
  onAdd: (status: TaskStatus) => void;
}

function isStatus(value: string): value is TaskStatus {
  return (TASK_STATUSES as string[]).includes(value);
}

export function KanbanBoard({ tasks, onOpen, onActions, onAdd }: KanbanBoardProps) {
  const updateStatus = useUpdateTaskStatus();
  const [activeTask, setActiveTask] = useState<Task | null>(null);

  const columns = useMemo(() => {
    const grouped: Record<TaskStatus, Task[]> = { Todo: [], InProgress: [], Done: [] };

    tasks.forEach((task) => grouped[task.status].push(task));
    TASK_STATUSES.forEach((status) => grouped[status].sort((a, b) => a.sortOrder - b.sortOrder));

    return grouped;
  }, [tasks]);

  const sensors = useSensors(
    // A small drag threshold on desktop, a short hold on touch: both keep taps and
    // page scrolling working while still allowing a comfortable drag.
    useSensor(PointerSensor, { activationConstraint: { distance: 6 } }),
    useSensor(TouchSensor, { activationConstraint: { delay: 180, tolerance: 8 } }),
    useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }),
  );

  const handleDragStart = (event: DragStartEvent) => {
    const task = tasks.find((item) => item.id === event.active.id) ?? null;
    setActiveTask(task);
    haptic('light');
  };

  const handleDragEnd = (event: DragEndEvent) => {
    const { active, over } = event;
    setActiveTask(null);

    if (!over) return;

    const task = tasks.find((item) => item.id === active.id);
    if (!task) return;

    const overId = String(over.id);
    const targetStatus: TaskStatus = isStatus(overId)
      ? overId
      : (tasks.find((item) => item.id === overId)?.status ?? task.status);

    const siblings = columns[targetStatus].filter((item) => item.id !== task.id);
    const overIndex = isStatus(overId) ? siblings.length : siblings.findIndex((item) => item.id === overId);
    const insertIndex = overIndex === -1 ? siblings.length : overIndex;

    const sortOrder = computeSortOrder(siblings, insertIndex);

    if (targetStatus === task.status && Math.abs(sortOrder - task.sortOrder) < 1e-9) {
      return;
    }

    haptic('medium');
    updateStatus.mutate({ id: task.id, status: targetStatus, sortOrder });
  };

  return (
    <DndContext
      sensors={sensors}
      collisionDetection={closestCorners}
      onDragStart={handleDragStart}
      onDragEnd={handleDragEnd}
      onDragCancel={() => setActiveTask(null)}
    >
      <div className="flex h-full snap-x snap-mandatory gap-3 overflow-x-auto px-2 pb-2 sm:snap-none sm:px-0">
        {TASK_STATUSES.map((status) => (
          <KanbanColumn
            key={status}
            status={status}
            tasks={columns[status]}
            onOpen={onOpen}
            onActions={onActions}
            onAdd={onAdd}
          />
        ))}
      </div>

      <DragOverlay dropAnimation={{ duration: 180, easing: 'cubic-bezier(0.22, 1, 0.36, 1)' }}>
        {activeTask ? <KanbanCardPreview task={activeTask} /> : null}
      </DragOverlay>
    </DndContext>
  );
}

/** Fractional ordering: a card slots between its new neighbours without renumbering the column. */
function computeSortOrder(siblings: Task[], insertIndex: number): number {
  if (siblings.length === 0) return 0;
  if (insertIndex <= 0) return siblings[0].sortOrder - 1;
  if (insertIndex >= siblings.length) return siblings[siblings.length - 1].sortOrder + 1;

  return (siblings[insertIndex - 1].sortOrder + siblings[insertIndex].sortOrder) / 2;
}
