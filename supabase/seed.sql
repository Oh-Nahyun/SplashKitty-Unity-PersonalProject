-- Tools/Supabase/make-seed.js가 만든 파일 (직접 고치지 않음)
begin;

truncate public.regions, public.rarities, public.size_grades, public.fish, public.upgrades, public.upgrade_tiers, public.collection_milestones, public.game_const;

insert into public.regions ("id", "name", "order", "unlock_cost", "value_multiplier", "required_prestige", "water_color", "ground_color", "background_tint", "bgm", "pond_style", "locked") values
    ('R1', '동네 연못', 1, 0, 1, 0, '#5FA8D3', '#8CC084', '#FFFFFF', 'bgm_pond', default, default),
    ('R2', '벚꽃 개울', 2, 5000, 12, 0, '#7EC8E3', '#F2C4CE', '#FFFFFF', 'bgm_stream', 'sakura', default),
    ('R3', '안개 호수', 3, 500000, 150, 0, '#8FA9B8', '#B8C4BB', '#F4F6FA', 'bgm_lake', 'mist', default),
    ('R4', '달빛 습지', 4, 50000000, 2000, 0, '#2E4A62', '#3B4D3A', '#6F7FB0', default, default, true),
    ('R5', '산호 석호', 5, 5000000000, 25000, 0, '#3CC8C8', '#F3E2B3', '#D2FFF6', default, default, true),
    ('R6', '별빛 심연', 6, 1000000000000, 300000, 3, '#1B1A4A', '#2B2440', '#5B4FA0', default, default, true);

insert into public.rarities ("id", "name", "rank", "weight", "value_multiplier", "color") values
    ('common', '일반', 1, 60, 1, '#D9D9D9'),
    ('uncommon', '고급', 2, 25, 3, '#7BD389'),
    ('rare', '희귀', 3, 10, 10, '#4DA3FF'),
    ('epic', '영웅', 4, 4, 40, '#B57BFF'),
    ('legendary', '전설', 5, 0.9, 200, '#FFC93C'),
    ('mythic', '신화', 6, 0.1, 1500, '#FF5C8A');

insert into public.size_grades ("id", "name", "probability", "value_multiplier", "visual_scale", "sort_order") values
    ('S', '소', 70, 0.8, 0.94, 1),
    ('M', '중', 22.9, 1, 1, 2),
    ('L', '대', 7, 1.5, 1.1, 3),
    ('K', '왕', 0.1, 3, 1.22, 4);

insert into public.fish ("id", "region_id", "rarity_id", "name", "color", "sprite_key", "sort_order") values
    ('R1_common', 'R1', 'common', '송사리', '#C9D6DF', 'fish_medaka', 1),
    ('R1_uncommon', 'R1', 'uncommon', '붕어', '#B7A57A', 'fish_crucian', 2),
    ('R1_rare', 'R1', 'rare', '비단잉어', '#FF8A5B', 'fish_kohaku', 3),
    ('R1_epic', 'R1', 'epic', '수염메기', '#6B5B4E', 'fish_catfish', 4),
    ('R1_legendary', 'R1', 'legendary', '황금붕어', '#FFD447', 'fish_golden', 5),
    ('R1_mythic', 'R1', 'mythic', '늙은 연못왕', '#9C6ADE', 'fish_ryukin', 6),
    ('R2_common', 'R2', 'common', '피라미', '#D8E2DC', 'fish_pale_chub', 7),
    ('R2_uncommon', 'R2', 'uncommon', '버들치', '#A3B18A', 'fish_minnow', 8),
    ('R2_rare', 'R2', 'rare', '무지개송어', '#FF9EBB', 'fish_rainbow_trout', 9),
    ('R2_epic', 'R2', 'epic', '벚꽃산천어', '#F7A1C4', 'fish_masu', 10),
    ('R2_legendary', 'R2', 'legendary', '꽃잎은어', '#FFE5EC', 'fish_ayu', 11),
    ('R2_mythic', 'R2', 'mythic', '봄의 정령어', '#C3F0CA', 'fish_spring_koi', 12),
    ('R3_common', 'R3', 'common', '빙어', '#E0F2F7', 'fish_smelt', 13),
    ('R3_uncommon', 'R3', 'uncommon', '쏘가리', '#A68A64', 'fish_mandarin', 14),
    ('R3_rare', 'R3', 'rare', '안개장어', '#9BB1C7', 'fish_eel', 15),
    ('R3_epic', 'R3', 'epic', '은빛 철갑상어', '#C0C8D0', 'fish_sturgeon', 16),
    ('R3_legendary', 'R3', 'legendary', '유령 가오리', '#E8E8FF', 'fish_ghost_ray', 17),
    ('R3_mythic', 'R3', 'mythic', '호수의 수호룡어', '#5FD3BC', 'fish_arowana', 18),
    ('R4_common', 'R4', 'common', '미꾸라지', '#8D7B68', 'fish_pink', 19),
    ('R4_uncommon', 'R4', 'uncommon', '가물치', '#4A4E44', 'fish_kohaku', 20),
    ('R4_rare', 'R4', 'rare', '반딧불 테트라', '#D4FF6B', 'fish_blue', 21),
    ('R4_epic', 'R4', 'epic', '초승달 아로와나', '#F2E8C4', 'fish_sanke', 22),
    ('R4_legendary', 'R4', 'legendary', '그림자 철갑상어', '#3A3550', 'fish_golden', 23),
    ('R4_mythic', 'R4', 'mythic', '만월의 용왕어', '#FFF3B0', 'fish_ryukin', 24),
    ('R5_common', 'R5', 'common', '흰동가리', '#FF8C42', 'fish_pink', 25),
    ('R5_uncommon', 'R5', 'uncommon', '파랑쥐치', '#3A86FF', 'fish_kohaku', 26),
    ('R5_rare', 'R5', 'rare', '가시복어', '#E9C46A', 'fish_blue', 27),
    ('R5_epic', 'R5', 'epic', '산호 나폴레옹', '#2A9D8F', 'fish_sanke', 28),
    ('R5_legendary', 'R5', 'legendary', '황금 개복치', '#FFB703', 'fish_golden', 29),
    ('R5_mythic', 'R5', 'mythic', '진주 고래상어', '#E0E1DD', 'fish_ryukin', 30),
    ('R6_common', 'R6', 'common', '별사탕 해파리', '#FFC6FF', 'fish_pink', 31),
    ('R6_uncommon', 'R6', 'uncommon', '심해 아귀', '#4B3F72', 'fish_kohaku', 32),
    ('R6_rare', 'R6', 'rare', '성운 리본장어', '#9D4EDD', 'fish_blue', 33),
    ('R6_epic', 'R6', 'epic', '혜성 청새치', '#48CAE4', 'fish_sanke', 34),
    ('R6_legendary', 'R6', 'legendary', '은하 실러캔스', '#7B2CBF', 'fish_golden', 35),
    ('R6_mythic', 'R6', 'mythic', '우주 고래', '#F1FAEE', 'fish_ryukin', 36);

insert into public.upgrades ("id", "name", "effect_type", "effect_per_level", "scales_with_tier", "base_cost", "growth_rate", "max_level", "description_format", "icon_key", "sort_order") values
    ('paw_size', '넓은 앞발', 'PawRadius', 1, false, 50, 1.12, 100, '판정 범위 +{0}%', 'upgrade_paw_size', 1),
    ('echo_paw', '메아리 발', 'EchoChance', 0.5, false, 150, 1.13, 200, '자동 찰박 공명 확률 +{0}%', 'upgrade_echo', 2),
    ('auto_splash', '부지런한 앞발', 'AutoSplash', 5, false, 300, 1.14, 200, '자동 찰박 속도 +{0}%', 'upgrade_auto', 3),
    ('paw_power', '두둑한 주머니', 'CatchValue', 5, true, 15, 1.07, 400, '직접 잡은 물고기 가격 +{0}%', 'upgrade_paw_power', 4),
    ('fish_shop', '생선 가게', 'SellPrice', 4, true, 150, 1.09, 500, '물고기 판매가 +{0}%', 'upgrade_shop', 5),
    ('fish_school', '물고기 떼', 'SchoolSize', 1, false, 120, 1.3, 30, '한 무리당 물고기 수 +{0}마리', 'upgrade_school', 6),
    ('water_plants', '물풀 정원', 'SpawnInterval', 0.5, false, 130, 1.11, 150, '물고기 등장 간격 -{0}%', 'upgrade_plants', 7),
    ('pond_expand', '연못 확장', 'MaxFish', 1, false, 140, 1.25, 50, '동시 등장 물고기 수 +{0}마리', 'upgrade_pond', 8),
    ('helper_hire', '동료 고양이 고용', 'HelperCount', 1, false, 500, 1.35, 30, '파란 튜브 탄 동료 +1마리', 'upgrade_helper_hire', 9),
    ('helper_skill', '동료 숙련도', 'HelperSpeed', 3, true, 600, 1.1, 300, '자동 포획 속도 +{0}%', 'upgrade_helper_skill', 10),
    ('critical_splash', '월척 예감', 'BigSizeChance', 0.3, false, 700, 1.15, 200, '큰 물고기 등장 확률 +{0}%', 'upgrade_critical', 11),
    ('bait_research', '미끼 연구', 'RareWeight', 1, true, 1000, 1.14, 250, '희귀 이상 등장 가중치 +{0}%', 'upgrade_bait', 12),
    ('lucky_bell', '행운의 방울', 'MythicChance', 0.5, true, 50000, 1.2, 100, '신화 등장 가중치 +{0}%', 'upgrade_bell', 13);

insert into public.upgrade_tiers ("tier", "level_max", "cost_multiplier", "material_count", "required_prestige", "material_fish_id", "required_region_id") values
    (1, 25, 1, 0, 0, default, default),
    (2, 50, 3, 20, 0, 'R1_uncommon', default),
    (3, 100, 9, 30, 0, 'R1_rare', 'R2'),
    (4, 200, 27, 30, 0, 'R3_rare', 'R3'),
    (5, 300, 81, 20, 1, 'R4_epic', 'R4'),
    (6, 500, 243, 10, 3, 'R5_legendary', 'R5');

insert into public.collection_milestones ("count", "bonus_percent") values
    (10, 10),
    (100, 25),
    (1000, 50),
    (10000, 100);

insert into public.game_const ("key", "value") values
    ('base_spawn_interval', 1.2),
    ('min_spawn_interval', 0.2),
    ('base_max_fish', 5),
    ('fish_lifetime', 10),
    ('base_paw_radius', 0.9),
    ('helper_base_interval', 3),
    ('breakthrough_coin_multiplier', 5),
    ('tier_effect_multiplier', 1.5),
    ('milestone_every', 10),
    ('milestone_bonus', 0.1),
    ('region_complete_bonus', 20),
    ('autosave_interval', 30),
    ('combo_window', 1.5),
    ('combo_bonus_min', 5),
    ('combo_bonus_per_step', 0.01),
    ('combo_bonus_max', 1),
    ('echo_charge_required', 3),
    ('echo_delay', 0.35),
    ('echo_radius', 2),
    ('auto_splash_interval', 2.5),
    ('auto_splash_min_interval', 0.35),
    ('auto_splash_idle_delay', 1.2),
    ('helper_paw_radius', 0.6),
    ('school_spread', 0.7),
    ('fever_gauge_catches', 30),
    ('fever_gauge_region_step', 10),
    ('fever_duration', 10),
    ('fever_value_multiplier', 2),
    ('fever_strike_time_scale', 0.7),
    ('fever_strike_cooldown', 0.03);

commit;
