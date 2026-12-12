CREATE TABLE IF NOT EXISTS developers(id uuid PRIMARY KEY DEFAULT gen_random_uuid(),email text UNIQUE NOT NULL,password_hash text NOT NULL,verified boolean NOT NULL DEFAULT false,created_at timestamptz DEFAULT now());

CREATE TABLE IF NOT EXISTS developer_sessions(token_hash text PRIMARY KEY,developer_id uuid NOT NULL REFERENCES developers(id),expires_at timestamptz NOT NULL);

CREATE TABLE IF NOT EXISTS verification_tokens(token_hash text PRIMARY KEY,developer_id uuid NOT NULL REFERENCES developers(id),expires_at timestamptz NOT NULL);

CREATE TABLE IF NOT EXISTS studios(id uuid PRIMARY KEY DEFAULT gen_random_uuid(),name text NOT NULL,created_at timestamptz DEFAULT now());

CREATE TABLE IF NOT EXISTS studio_members(studio_id uuid REFERENCES studios(id),developer_id uuid REFERENCES developers(id),role text NOT NULL CHECK(role IN ('owner','admin','developer','viewer')),PRIMARY KEY(studio_id,developer_id));

CREATE TABLE IF NOT EXISTS titles(id uuid PRIMARY KEY DEFAULT gen_random_uuid(),studio_id uuid NOT NULL REFERENCES studios(id),name text NOT NULL,created_at timestamptz DEFAULT now());

CREATE TABLE IF NOT EXISTS title_members(title_id uuid REFERENCES titles(id),developer_id uuid REFERENCES developers(id),role text NOT NULL CHECK(role IN ('admin','developer','viewer')),PRIMARY KEY(title_id,developer_id));

CREATE TABLE IF NOT EXISTS invitations(id uuid PRIMARY KEY DEFAULT gen_random_uuid(),studio_id uuid NOT NULL REFERENCES studios(id),title_id uuid REFERENCES titles(id),developer_id uuid NOT NULL REFERENCES developers(id),role text NOT NULL CHECK(role IN ('developer','viewer')),token_hash text UNIQUE NOT NULL,expires_at timestamptz NOT NULL,accepted_at timestamptz);

CREATE TABLE IF NOT EXISTS players(title_id uuid REFERENCES titles(id),id uuid DEFAULT gen_random_uuid(),device_hash text NOT NULL,created_at timestamptz DEFAULT now(),last_seen timestamptz DEFAULT now(),PRIMARY KEY(title_id,id),UNIQUE(title_id,device_hash));

CREATE TABLE IF NOT EXISTS player_sessions(token_hash text PRIMARY KEY,title_id uuid NOT NULL,player_id uuid NOT NULL,expires_at timestamptz NOT NULL,FOREIGN KEY(title_id,player_id) REFERENCES players(title_id,id));

CREATE TABLE IF NOT EXISTS currencies(title_id uuid REFERENCES titles(id),code text,name text NOT NULL,initial_balance bigint NOT NULL DEFAULT 0 CHECK(initial_balance BETWEEN 0 AND 1000000000),PRIMARY KEY(title_id,code));

CREATE TABLE IF NOT EXISTS balances(title_id uuid,player_id uuid,code text,amount bigint NOT NULL CHECK(amount BETWEEN 0 AND 1000000000000),PRIMARY KEY(title_id,player_id,code),FOREIGN KEY(title_id,player_id) REFERENCES players(title_id,id),FOREIGN KEY(title_id,code) REFERENCES currencies(title_id,code));

CREATE TABLE IF NOT EXISTS catalog(title_id uuid REFERENCES titles(id),item_id text,name text NOT NULL,currency text NOT NULL,price bigint NOT NULL CHECK(price BETWEEN 0 AND 1000000000),metadata jsonb NOT NULL DEFAULT '{}',PRIMARY KEY(title_id,item_id),FOREIGN KEY(title_id,currency) REFERENCES currencies(title_id,code));

CREATE TABLE IF NOT EXISTS inventory(title_id uuid,player_id uuid,item_id text,granted_at timestamptz DEFAULT now(),PRIMARY KEY(title_id,player_id,item_id),FOREIGN KEY(title_id,player_id) REFERENCES players(title_id,id),FOREIGN KEY(title_id,item_id) REFERENCES catalog(title_id,item_id));

CREATE TABLE IF NOT EXISTS scripts(title_id uuid REFERENCES titles(id),name text,definition jsonb NOT NULL,version integer NOT NULL DEFAULT 1,PRIMARY KEY(title_id,name));

CREATE TABLE IF NOT EXISTS script_claims(title_id uuid,player_id uuid,name text,claimed_at timestamptz DEFAULT now(),PRIMARY KEY(title_id,player_id,name),FOREIGN KEY(title_id,player_id) REFERENCES players(title_id,id));

CREATE INDEX IF NOT EXISTS developer_session_expiry ON developer_sessions(expires_at);

CREATE INDEX IF NOT EXISTS player_session_expiry ON player_sessions(expires_at);

CREATE INDEX IF NOT EXISTS titles_studio ON titles(studio_id);

CREATE INDEX IF NOT EXISTS studio_members_developer ON studio_members(developer_id);

CREATE INDEX IF NOT EXISTS title_members_developer ON title_members(developer_id);
