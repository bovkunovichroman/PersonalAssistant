import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { tagsApi } from '@/api/endpoints';

export const TAGS_KEY = ['tags'] as const;

export function useTagsQuery() {
  return useQuery({
    queryKey: TAGS_KEY,
    queryFn: () => tagsApi.list(),
    staleTime: 60_000,
  });
}

export function useCreateTag() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ name, colorHex }: { name: string; colorHex: string }) => tagsApi.create(name, colorHex),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: TAGS_KEY }),
  });
}

export function useUpdateTag() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, name, colorHex }: { id: string; name: string; colorHex: string }) =>
      tagsApi.update(id, name, colorHex),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: TAGS_KEY });
      void queryClient.invalidateQueries({ queryKey: ['tasks'] });
    },
  });
}

export function useDeleteTag() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => tagsApi.remove(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: TAGS_KEY });
      void queryClient.invalidateQueries({ queryKey: ['tasks'] });
    },
  });
}
