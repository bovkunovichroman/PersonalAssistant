import { useMemo, useState } from 'react';
import {
  DndContext,
  DragOverlay,
  KeyboardSensor,
  MouseSensor,
  TouchSensor,
  closestCorners,
  useSensor,
  useSensors,
  type DragEndEvent,
  type DragOverEvent,
  type DragStartEvent,
} from '@dnd-kit/core';
import { arrayMove, sortableKeyboardCoordinates } from '@dnd-kit/sortable';
import { KanbanCardPreview } from './KanbanCard';
import { KanbanColumn } from './KanbanColumn';
import { useUpdateTaskStatus } from '@/hooks/useTasks';
import { haptic } from '@/lib/haptics';
import { TASK_STATUSES, type Task, type TaskStatus } from '@/types';

type Columns = Record<TaskStatus, Task[]>;

interface KanbanBoardProps {
  tasks: Task[];
  onOpen: (task: Task) => void;
  onActions: (task: Task) => void;
  onAdd: (status: TaskStatus) => void;
}

function isStatus(value: string): value is TaskStatus {
  return (TASK_STATUSES as string[]).includes(value);
}

function columnOf(columns: Columns, taskId: string): TaskStatus | null {
  return TASK_STATUSES.find((status) => columns[status].some((task) => task.id === taskId)) ?? null;
}

export function KanbanBoard({ tasks, onOpen, onActions, onAdd }: KanbanBoardProps) {
  const updateStatus = useUpdateTaskStatus();
  const [activeTask, setActiveTask] = useState<Task | null>(null);

  // While a drag is in flight the board renders this arrangement instead of the
  // server's, so cards visibly move between columns under the cursor the way a
  // Jira board does. Null whenever nothing is being dragged.
  const [draft, setDraft] = useState<Columns | null>(null);

  const serverColumns = useMemo(() => {
    const grouped: Columns = { Todo: [], InProgress: [], Done: [] };

    tasks.forEach((task) => grouped[task.status].push(task));
    TASK_STATUSES.forEach((status) => grouped[status].sort((a, b) => a.sortOrder - b.sortOrder));

    return grouped;
  }, [tasks]);

  const columns = draft ?? serverColumns;

  const sensors = useSensors(
    // Mouse and touch are split deliberately. A mouse drag starts after a few
    // pixels; a touch drag waits out a hold, which leaves plain swipes free to
    // scroll the column instead of dragging the card under the finger.
    useSensor(MouseSensor, { activationConstraint: { distance: 6 } }),
    useSensor(TouchSensor, { activationConstraint: { delay: 200, tolerance: 8 } }),
    useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }),
  );

  const handleDragStart = (event: DragStartEvent) => {
    setActiveTask(tasks.find((item) => item.id === event.active.id) ?? null);
    setDraft(serverColumns);
    haptic('light');
  };

  /** Moves the dragged card into the column it is currently hovering. */
  const handleDragOver = (event: DragOverEvent) => {
    const { active, over } = event;
    if (!over) return;

    const activeId = String(active.id);
    const overId = String(over.id);

    setDraft((current) => {
      const source = current ?? serverColumns;
      const from = columnOf(source, activeId);
      const to = isStatus(overId) ? overId : columnOf(source, overId);

      // Reordering inside one column is handled on drop; SortableContext already
      // animates the neighbours, and mutating here would fight those transforms.
      if (!from || !to || from === to) return current;

      const moving = source[from].find((task) => task.id === activeId);
      if (!moving) return current;

      const target = source[to];
      let insertAt = target.length;

      if (!isStatus(overId)) {
        const overIndex = target.findIndex((task) => task.id === overId);
        if (overIndex !== -1) {
          // Dropping past the midpoint of a card means "after it", not "before".
          const draggedTop = active.rect.current.translated?.top;
          const isBelow = draggedTop !== undefined && draggedTop > over.rect.top + over.rect.height / 2;
          insertAt = overIndex + (isBelow ? 1 : 0);
        }
      }

      return {
        ...source,
        [from]: source[from].filter((task) => task.id !== activeId),
        [to]: [
          ...target.slice(0, insertAt),
          { ...moving, status: to },
          ...target.slice(insertAt),
        ],
      };
    });
  };

  const handleDragEnd = (event: DragEndEvent) => {
    const { active, over } = event;
    const arrangement = draft ?? serverColumns;

    setActiveTask(null);
    setDraft(null);

    if (!over) return;

    const activeId = String(active.id);
    const task = tasks.find((item) => item.id === activeId);
    const targetStatus = columnOf(arrangement, activeId);
    if (!task || !targetStatus) return;

    let list = arrangement[targetStatus];
    let index = list.findIndex((item) => item.id === activeId);

    // Cross-column moves were positioned during the drag; a same-column drop is
    // resolved here against whichever card was released on.
    const overId = String(over.id);
    if (!isStatus(overId)) {
      const overIndex = list.findIndex((item) => item.id === overId);
      if (overIndex !== -1 && overIndex !== index) {
        list = arrayMove(list, index, overIndex);
        index = overIndex;
      }
    }

    const siblings = list.filter((item) => item.id !== activeId);
    const sortOrder = computeSortOrder(siblings, index);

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
      onDragOver={handleDragOver}
      onDragEnd={handleDragEnd}
      onDragCancel={() => {
        setActiveTask(null);
        setDraft(null);
      }}
    >
      <div className="flex h-full snap-x snap-mandatory gap-3 overflow-x-auto px-2 pb-2 sm:snap-none sm:px-0">
        {TASK_STATUSES.map((status) => (
          <KanbanColumn
            key={status}
            status={status}
            tasks={columns[status]}
            dragging={activeTask !== null}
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
