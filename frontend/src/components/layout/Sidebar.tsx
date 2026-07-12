/**
 * Barra lateral: logo, botão nova conversa, lista de conversas
 */
import { useChatStore } from '@/stores/chat-store';
import { PlusIcon } from 'lucide-react';
import { ScrollArea } from '@/components/ui/scroll-area';
import { ConversationListItem } from '@/components/conversation/ConversationListItem';
import { Skeleton } from '@/components/ui/skeleton';
import { Button } from '@/components/ui/button';

export function Sidebar() {
  const conversations = useChatStore(state => state.conversations);
  const activeConversationId = useChatStore(state => state.activeConversationId);
  const selectConversation = useChatStore(state => state.selectConversation);
  const startNewConversation = useChatStore(state => state.startNewConversation);
  const isLoadingConversations = useChatStore(state => state.isLoadingConversations);

  function handleNewConversation() {
    startNewConversation();
  }

  return (
    <aside className="flex w-[280px] shrink-0 flex-col bg-surface border-r border-border-subtle">

      {/* Header */}
      <div className="flex items-center gap-2.5 px-5 pt-5 pb-4">
        <img src="/logo.png" alt="Claude Personal Assistant" className="h-[60px] w-[60px]" />
        <div>
          <p className="text-[18px] leading-tight font-semibold">Claude</p>
          <p className="text-[12px] text-text-muted tracking-wide">Personal Assistant</p>
        </div>
      </div>

      {/* Botão "Nova conversa" */}
      <div className="px-4 pb-4">
        <Button
          type="button"
          disabled={isLoadingConversations}
          className="h-10 w-full gap-2 rounded-[10px] bg-brand text-sm font-semibold text-app-background hover:bg-brand-hover"
          onClick={handleNewConversation}
        >
          <PlusIcon className="size-4" />
          Novo bate-papo
        </Button>
      </div>

      {/* Label de "Conversas" */}
      <p className="px-5 pb-2 text-[11px] font-semibold uppercase tracking-[0.08em] text-text-muted">
        Recent
      </p>

      {/* Lista de conversas */}
      <ScrollArea className="flex-1 px-2.5 pb-4">
        {isLoadingConversations ? (
          <div className="flex flex-col gap-0.5">
            {Array.from({ length: 4 }).map((_, index) => (
              <Skeleton key={index} className="h-[52px] w-full rounded-[10px]" />
            ))}
          </div>
        ) : (
          conversations.map(conv => (
            <ConversationListItem
              key={conv.id}
              conversation={conv}
              isActive={conv.id === activeConversationId}
              onSelect={selectConversation}
            />
          ))
        )}
      </ScrollArea>
    </aside>
  );
}