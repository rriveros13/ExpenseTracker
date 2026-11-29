-- Idempotent schema: every statement can run again on an existing database without changes or errors.
-- Business rules live in the Domain layer; these constraints are a second line of defense for data integrity.

CREATE TABLE IF NOT EXISTS users (
    id            uuid         PRIMARY KEY,
    email         varchar(254) NOT NULL,
    display_name  varchar(100) NOT NULL,
    password_hash text         NOT NULL,
    created_at    timestamptz  NOT NULL,
    CONSTRAINT uq_users_email UNIQUE (email),
    CONSTRAINT ck_users_email_lowercase CHECK (email = lower(email))
);
