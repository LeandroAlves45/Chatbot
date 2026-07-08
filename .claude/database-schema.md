# Database Schema

## Entity Relationship Diagram

Users
  id (PK)
  email (unique)
  created_at

Conversations
  id (PK)
  user_id (FK -> Users)
  title
  created_at
  updated_at

Messages
  id (PK)
  conversation_id (FK -> Conversations)
  role (enum: user, assistant)
  content
  image_url (nullable)
  created_at

## SQL Schema

CREATE TABLE users (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  email VARCHAR(255) UNIQUE NOT NULL,
  created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE conversations (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  title VARCHAR(255) DEFAULT 'New Conversation',
  created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
  updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE messages (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  conversation_id UUID NOT NULL REFERENCES conversations(id) ON DELETE CASCADE,
  role VARCHAR(50) NOT NULL CHECK (role IN ('user', 'assistant')),
  content TEXT NOT NULL,
  image_url VARCHAR(500) NULLABLE,
  created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_conversations_user_id ON conversations(user_id);
CREATE INDEX idx_messages_conversation_id ON messages(conversation_id);
CREATE INDEX idx_messages_created_at ON messages(created_at);

## Relationships

Utilizador pode ter múltiplas conversations. Cada conversation contém múltiplas messages. Messages referem conversation exata. Deletion cascata: eliminar user elimina conversations e messages.

## Data Types

UUID para IDs reduz colisões. VARCHAR para strings. TEXT para content longo. TIMESTAMP com default CURRENT_TIMESTAMP. Enum CHECK constraint garante valores válidos.

## Índices

Conversation by user_id otimiza queries de listing. Message by conversation_id otimiza loading histórico. Message by created_at otimiza ordenação.

## Constraints

NOT NULL em campos obrigatórios. UNIQUE em email. FOREIGN KEY com ON DELETE CASCADE. CHECK constraint em role.

## Future Extensions (Não Sprint 1)

Para Sprint 3: Tabela de cache metadata. Para Sprint 4: Tabela de audit logs. Sem impacto em schema atual.

## Development vs Production

PostgreSQL em ambos os ambientes (dev via Docker local, produção via Neon). Mesmo schema, mesmas migrations EF Core em ambos — sem divergência entre motores de base de dados.
