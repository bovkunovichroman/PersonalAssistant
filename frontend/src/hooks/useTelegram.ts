import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { telegramApi } from '@/api/endpoints';
import { SETTINGS_KEY } from './useSettings';

export function useSetTelegramBotToken() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (botToken: string) => telegramApi.setBotToken(botToken),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: SETTINGS_KEY }),
  });
}

export function useStartTelegramLink() {
  return useMutation({
    mutationFn: () => telegramApi.startLink(),
  });
}

/** Polls link status every 2s while a link code is being shown to the user. */
export function useTelegramLinkStatus(enabled: boolean) {
  return useQuery({
    queryKey: ['telegram-link-status'],
    queryFn: () => telegramApi.linkStatus(),
    enabled,
    refetchInterval: (query) => (query.state.data?.linked ? false : 2000),
  });
}

export function useUnlinkTelegram() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => telegramApi.unlink(),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: SETTINGS_KEY }),
  });
}

export function useSendTelegramTest() {
  return useMutation({
    mutationFn: () => telegramApi.sendTest(),
  });
}
