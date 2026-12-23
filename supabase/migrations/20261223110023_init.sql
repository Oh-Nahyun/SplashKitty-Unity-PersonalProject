-- 찰박냥! 서버 스키마
-- 기획 데이터는 누구나 읽기만, 유저 저장은 로그인한 본인 행만 읽고 쓸 수 있음

-- ───────────────────────── 기획 데이터 ─────────────────────────

create table public.regions (
    id text primary key,
    name text not null,
    "order" integer not null unique,
    unlock_cost double precision not null check (unlock_cost >= 0),
    value_multiplier double precision not null check (value_multiplier > 0),
    required_prestige integer not null default 0 check (required_prestige >= 0),
    water_color text not null,
    ground_color text not null,
    background_tint text not null,
    pond_style text not null default '',
    bgm text not null default '',
    locked boolean not null default false
);

create table public.rarities (
    id text primary key,
    name text not null,
    rank integer not null unique,
    weight double precision not null check (weight >= 0),
    value_multiplier double precision not null check (value_multiplier > 0),
    color text not null
);

create table public.size_grades (
    id text primary key,
    sort_order integer not null unique,
    name text not null,
    probability double precision not null check (probability >= 0),
    value_multiplier double precision not null check (value_multiplier > 0),
    visual_scale double precision not null check (visual_scale > 0)
);

create table public.fish (
    id text primary key,
    sort_order integer not null unique,
    region_id text not null references public.regions (id),
    rarity_id text not null references public.rarities (id),
    name text not null,
    color text not null,
    sprite_key text not null
);

create table public.upgrades (
    id text primary key,
    sort_order integer not null unique,
    name text not null,
    effect_type text not null,
    effect_per_level double precision not null,
    scales_with_tier boolean not null default false,
    base_cost double precision not null check (base_cost > 0),
    growth_rate double precision not null check (growth_rate >= 1),
    max_level integer not null check (max_level > 0),
    description_format text not null,
    icon_key text not null
);

create table public.upgrade_tiers (
    tier integer primary key check (tier >= 1),
    level_max integer not null check (level_max > 0),
    cost_multiplier double precision not null check (cost_multiplier > 0),
    material_fish_id text references public.fish (id),
    material_count integer not null default 0 check (material_count >= 0),
    required_region_id text references public.regions (id),
    required_prestige integer not null default 0 check (required_prestige >= 0)
);

create table public.collection_milestones (
    count integer primary key check (count > 0),
    bonus_percent double precision not null
);

create table public.game_const (
    key text primary key,
    value double precision not null
);

create index fish_region_id_idx on public.fish (region_id);
create index fish_rarity_id_idx on public.fish (rarity_id);
create index upgrade_tiers_material_fish_id_idx on public.upgrade_tiers (material_fish_id);
create index upgrade_tiers_required_region_id_idx on public.upgrade_tiers (required_region_id);

do $$
declare
    t text;
begin
    foreach t in array array['regions', 'rarities', 'size_grades', 'fish', 'upgrades', 'upgrade_tiers',
        'collection_milestones', 'game_const']
    loop
        execute format('alter table public.%I enable row level security', t);
        execute format('revoke all on table public.%I from anon, authenticated', t);
        execute format('grant select on table public.%I to anon, authenticated', t);
        execute format('create policy "누구나 읽기" on public.%I for select to anon, authenticated using (true)', t);
    end loop;
end
$$;

-- 게임이 읽는 이름(camelCase)으로 묶은 기획 데이터 전체. 버전은 내용으로 계산하므로 표를 고치면 저절로 바뀜
create function public.game_tables() returns jsonb
language sql stable set search_path = ''
as $$
    with source (name, rows) as (
        select 'regions', (select jsonb_agg(jsonb_build_object(
            'id', id, 'name', name, 'order', "order", 'unlockCost', unlock_cost, 'valueMultiplier', value_multiplier,
            'requiredPrestige', required_prestige, 'waterColor', water_color, 'groundColor', ground_color,
            'backgroundTint', background_tint, 'pondStyle', pond_style, 'bgm', bgm, 'locked', locked)
            order by "order") from public.regions)
        union all
        select 'rarities', (select jsonb_agg(jsonb_build_object(
            'id', id, 'name', name, 'rank', rank, 'weight', weight, 'valueMultiplier', value_multiplier, 'color', color)
            order by rank) from public.rarities)
        union all
        select 'size_grades', (select jsonb_agg(jsonb_build_object(
            'id', id, 'name', name, 'probability', probability, 'valueMultiplier', value_multiplier,
            'visualScale', visual_scale)
            order by sort_order) from public.size_grades)
        union all
        select 'fish', (select jsonb_agg(jsonb_build_object(
            'id', id, 'regionId', region_id, 'rarityId', rarity_id, 'name', name, 'color', color, 'spriteKey', sprite_key)
            order by sort_order) from public.fish)
        union all
        select 'upgrades', (select jsonb_agg(jsonb_build_object(
            'id', id, 'name', name, 'effectType', effect_type, 'effectPerLevel', effect_per_level,
            'scalesWithTier', scales_with_tier, 'baseCost', base_cost, 'growthRate', growth_rate, 'maxLevel', max_level,
            'descriptionFormat', description_format, 'iconKey', icon_key)
            order by sort_order) from public.upgrades)
        union all
        select 'upgrade_tiers', (select jsonb_agg(jsonb_build_object(
            'tier', tier, 'levelMax', level_max, 'costMultiplier', cost_multiplier,
            'materialFishId', coalesce(material_fish_id, ''), 'materialCount', material_count,
            'requiredRegionId', coalesce(required_region_id, ''), 'requiredPrestige', required_prestige)
            order by tier) from public.upgrade_tiers)
        union all
        select 'collection_milestones', (select jsonb_agg(jsonb_build_object(
            'count', count, 'bonusPercent', bonus_percent)
            order by count) from public.collection_milestones)
        union all
        select 'game_const', (select jsonb_agg(jsonb_build_object('key', key, 'value', value)
            order by key) from public.game_const)
    ),
    packed (tables) as (
        select jsonb_agg(jsonb_build_object(
            'name', name, 'json', jsonb_build_object('rows', coalesce(rows, '[]'::jsonb))::text)
            order by name) from source
    )
    select jsonb_build_object('version', left(md5(tables::text), 12), 'tables', tables) from packed;
$$;

create function public.game_tables_version() returns jsonb
language sql stable set search_path = ''
as $$
    select jsonb_build_object('version', public.game_tables() ->> 'version');
$$;

revoke all on function public.game_tables(), public.game_tables_version() from public, anon, authenticated;
grant execute on function public.game_tables(), public.game_tables_version() to anon, authenticated;

-- ───────────────────────── 유저 데이터 ─────────────────────────

create table public.user_saves (
    user_id uuid primary key references auth.users (id) on delete cascade,
    revision integer not null check (revision > 0),
    save_id text not null,
    -- 재화, 강화, 지역, 도감 등 게임의 UserData 전체
    data jsonb not null check (jsonb_typeof(data) = 'object' and octet_length(data::text) <= 262144),
    created_at timestamptz not null default now(),
    updated_at timestamptz not null default now()
);

alter table public.user_saves enable row level security;
revoke all on table public.user_saves from anon, authenticated;
grant select, insert, update on table public.user_saves to authenticated;

create policy "본인 기록 읽기" on public.user_saves for select to authenticated
    using ((select auth.uid()) = user_id);
create policy "본인 기록 만들기" on public.user_saves for insert to authenticated
    with check ((select auth.uid()) = user_id);
create policy "본인 기록 고치기" on public.user_saves for update to authenticated
    using ((select auth.uid()) = user_id) with check ((select auth.uid()) = user_id);

-- 저장한 적이 없으면 revision 0
create function public.load_user_save() returns jsonb
language sql stable set search_path = ''
as $$
    select coalesce(
        (select jsonb_build_object('revision', revision, 'saveId', save_id, 'data', data::text)
            from public.user_saves where user_id = (select auth.uid())),
        jsonb_build_object('revision', 0, 'saveId', '', 'data', ''));
$$;

-- p_base_revision이 서버 저장 번호와 같을 때만 저장. 다른 기기가 먼저 저장했으면 409
create function public.store_user_save(p_base_revision integer, p_save_id text, p_data text) returns jsonb
language plpgsql set search_path = ''
as $$
declare
    v_user uuid := (select auth.uid());
    v_revision integer;
begin
    if coalesce(p_save_id, '') = '' then
        raise sqlstate 'PT400' using message = 'save id is required';
    end if;

    -- 응답을 못 받아 다시 보낸 같은 저장이면 그대로 성공
    select revision into v_revision from public.user_saves where user_id = v_user and save_id = p_save_id;
    if found then
        return jsonb_build_object('revision', v_revision, 'saveId', p_save_id);
    end if;

    if p_base_revision = 0 then
        insert into public.user_saves (user_id, revision, save_id, data)
            values (v_user, 1, p_save_id, p_data::jsonb)
            on conflict (user_id) do nothing
            returning revision into v_revision;
    else
        update public.user_saves
            set revision = revision + 1, save_id = p_save_id, data = p_data::jsonb, updated_at = now()
            where user_id = v_user and revision = p_base_revision
            returning revision into v_revision;
    end if;

    if v_revision is null then
        raise sqlstate 'PT409' using message = 'saved from another device';
    end if;

    return jsonb_build_object('revision', v_revision, 'saveId', p_save_id);
end
$$;

revoke all on function public.load_user_save(), public.store_user_save(integer, text, text)
    from public, anon, authenticated;
grant execute on function public.load_user_save(), public.store_user_save(integer, text, text) to authenticated;
