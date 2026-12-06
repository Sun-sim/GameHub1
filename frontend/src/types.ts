export interface User {
  id: number;
  username: string;
  nickname: string;
  createdAt: string;
  token: string;
}
export interface Team {
  id: number;
  title: string;
  game: string;
  description: string;
  maxPlayers: number;
  createdAt: string;
  isClosed: boolean;
  memberCount: number;
  creatorId: number;
}
export interface Member {
  userId: number;
  username: string;
  nickname: string;
  joinedAt: string;
  isOwner: boolean;
}
export interface Page<T> {
  items: T[];
  totalCount: number;
  totalPages: number;
  page: number;
  pageSize: number;
}
export interface Chat {
  senderId: number;
  nickname: string;
  content: string;
  sentAt: string;
}
export interface Message extends Chat {
  receiverId: number;
  id: number;
  conversationId: number;
  isRead: boolean;
}
export interface Conversation {
  id: number;
  otherUserId: number;
  otherNickname: string;
  lastMessage: string | null;
  lastMessageAt: string | null;
  unreadCount: number;
}
export function time(value?: string | null) {
  return value
    ? new Date(
        /Z$|[+-]\d\d:\d\d$/i.test(value) ? value : value + "Z",
      ).toLocaleString("zh-CN", {
        month: "short",
        day: "numeric",
        hour: "2-digit",
        minute: "2-digit",
      })
    : "";
}

export interface Post {
  id: number;
  authorId: number;
  authorNickname: string;
  title: string;
  content: string;
  createdAt: string;
  updatedAt: string | null;
  commentCount: number;
  likeCount: number;
}
export interface Reply {
  id: number;
  postId: number;
  userId: number;
  nickname: string;
  content: string;
  createdAt: string;
}
