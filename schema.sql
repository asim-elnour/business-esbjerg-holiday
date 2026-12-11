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
    friday_to      time,
    -- el muhasib wel system owner tnenhom bizidu schedules, fa bnkhazzen meen w imta
    created_at     timestamptz not null default now(),
    created_by_id  uuid not null references users (id)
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
    id         uuid primary key default gen_random_uuid(),
    day        date not null,
    name       text not null,
    -- el mamsuh byidall ashan el history: bas bnhutt imta w meen masaho
    deleted_at timestamptz,
    deleted_by_id uuid references users (id)
);

-- yom ijaza wahad la kol tarikh, w el mamsuh ma byinhasab
create unique index on days_off (day) where deleted_at is null;

-- qeema jdida btibda min tarikh, el qadima btdall lal madi
create table settings
(
    id         uuid primary key default gen_random_uuid(),
    name       text not null,
    value      numeric not null,
    valid_from date not null,
    -- nafs el shi: el qeema el mamsuha btidall maa imta w meen
    deleted_at timestamptz,
    deleted_by_id uuid references users (id)
);

-- qeema wahde la kol qanun min kol tarikh, w el mamsuha ma btinhasab
create unique index on settings (name, valid_from) where deleted_at is null;

-- qeyam Business Esbjerg min el awwal, w el system owner bizid qeyam jdida baadein
insert into settings (name, value, valid_from)
values ('weeks1to5_days_per_month', 2.08, '2000-01-01'),
       ('week6_hours_per_month', 3.083, '2000-01-01'),
       ('full_time_hours', 37, '2000-01-01'),
       ('week6_enabled', 1, '2000-01-01'),
       ('notice_main_months', 3, '2000-01-01'),
       ('notice_other_months', 1, '2000-01-01'),
       ('main_holiday_days', 15, '2000-01-01'),
       ('transfer_enabled', 0, '2000-01-01');

-- el ijazat el rasmiya bil Danmark, w 24 w 31 December min el sharike
-- lahad 2028, ashan el talab mumkin lahad sanatein qudam; el sanin el baadha bizidha el owner min Settings
insert into days_off (day, name)
values ('2026-01-01', 'Nytårsdag'),
       ('2026-04-02', 'Skærtorsdag'),
       ('2026-04-03', 'Langfredag'),
       ('2026-04-05', 'Påskedag'),
       ('2026-04-06', '2. påskedag'),
       ('2026-05-14', 'Kristi himmelfartsdag'),
       ('2026-05-24', 'Pinsedag'),
       ('2026-05-25', '2. pinsedag'),
       ('2026-12-24', 'Juleaftensdag'),
       ('2026-12-25', 'Juledag'),
       ('2026-12-26', '2. juledag'),
       ('2026-12-31', 'Nytårsaftensdag'),
       ('2027-01-01', 'Nytårsdag'),
       ('2027-03-25', 'Skærtorsdag'),
       ('2027-03-26', 'Langfredag'),
       ('2027-03-28', 'Påskedag'),
       ('2027-03-29', '2. påskedag'),
       ('2027-05-06', 'Kristi himmelfartsdag'),
       ('2027-05-16', 'Pinsedag'),
       ('2027-05-17', '2. pinsedag'),
       ('2027-12-24', 'Juleaftensdag'),
       ('2027-12-25', 'Juledag'),
       ('2027-12-26', '2. juledag'),
       ('2027-12-31', 'Nytårsaftensdag'),
       ('2028-01-01', 'Nytårsdag'),
       ('2028-04-13', 'Skærtorsdag'),
       ('2028-04-14', 'Langfredag'),
       ('2028-04-16', 'Påskedag'),
       ('2028-04-17', '2. påskedag'),
       ('2028-05-25', 'Kristi himmelfartsdag'),
       ('2028-06-04', 'Pinsedag'),
       ('2028-06-05', '2. pinsedag'),
       ('2028-12-24', 'Juleaftensdag'),
       ('2028-12-25', 'Juledag'),
       ('2028-12-26', '2. juledag'),
       ('2028-12-31', 'Nytårsaftensdag');
