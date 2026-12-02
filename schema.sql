-- kol marra btishghalo bimsah kol shi w bibni el tables min jdid
drop schema if exists public cascade;
create schema public;

create table users
(
    id            uuid primary key default gen_random_uuid(),
    email         text not null unique,
    name          text not null,
    password_hash text not null,
    role          text not null,
    first_day     date not null,
    last_day      date
);

-- ma bnghayyer schedule, kol taghyir row jdid min yom el ithnein
create table schedules
(
    id             uuid primary key default gen_random_uuid(),
    user_id        uuid not null references users (id),
    valid_from     date not null,
    monday_from    time,
    monday_to      time,
    tuesday_from   time,
    tuesday_to     time,
    wednesday_from time,
    wednesday_to   time,
    thursday_from  time,
    thursday_to    time,
    friday_from    time,
    friday_to      time
);

-- kind: holiday, cancel aw transfer
create table holiday_requests
(
    id         uuid primary key default gen_random_uuid(),
    user_id    uuid not null references users (id),
    kind       text not null,
    account    text not null,
    first_day  date,
    last_day   date,
    cancels_id uuid references holiday_requests (id),
    hours      numeric(6, 2),
    status     text not null default 'waiting',
    asked_at   timestamptz not null default now(),
    decided_at timestamptz
);

create table days_off
(
    id   uuid primary key default gen_random_uuid(),
    day  date not null unique,
    name text not null
);

-- qeema jdida btibda min tarikh, el qadima btdall lal madi
create table settings
(
    id         uuid primary key default gen_random_uuid(),
    name       text not null,
    value      numeric not null,
    valid_from date not null,
    unique (name, valid_from)
);
