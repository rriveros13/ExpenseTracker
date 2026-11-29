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

CREATE TABLE IF NOT EXISTS categories (
    id   uuid        PRIMARY KEY,
    name varchar(50) NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_categories_name ON categories (lower(name));

CREATE TABLE IF NOT EXISTS expenses (
    id           uuid          PRIMARY KEY,
    user_id      uuid          NOT NULL,
    category_id  uuid          NOT NULL,
    description  varchar(200)  NOT NULL,
    amount       numeric(12,2) NOT NULL,
    expense_date date          NOT NULL,
    created_at   timestamptz   NOT NULL,
    updated_at   timestamptz   NOT NULL,
    CONSTRAINT fk_expenses_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT fk_expenses_category FOREIGN KEY (category_id) REFERENCES categories (id) ON DELETE RESTRICT,
    CONSTRAINT ck_expenses_amount_positive CHECK (amount > 0)
);

-- Every expense query filters by owner and sorts by date: one index serves both.
CREATE INDEX IF NOT EXISTS ix_expenses_user_date ON expenses (user_id, expense_date DESC);

-- Reference data: the fixed category catalog. Fixed ids keep every environment identical.
INSERT INTO categories (id, name) VALUES
    ('019ad2c0-0000-7000-8000-000000000001', 'Food'),
    ('019ad2c0-0000-7000-8000-000000000002', 'Transport'),
    ('019ad2c0-0000-7000-8000-000000000003', 'Housing'),
    ('019ad2c0-0000-7000-8000-000000000004', 'Utilities'),
    ('019ad2c0-0000-7000-8000-000000000005', 'Health'),
    ('019ad2c0-0000-7000-8000-000000000006', 'Entertainment'),
    ('019ad2c0-0000-7000-8000-000000000007', 'Education'),
    ('019ad2c0-0000-7000-8000-000000000008', 'Other')
ON CONFLICT DO NOTHING;
