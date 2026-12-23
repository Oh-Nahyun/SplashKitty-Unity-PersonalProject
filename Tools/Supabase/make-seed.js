// 내장 기획 데이터(JSON)로 supabase/seed.sql을 만듦. 실행: node Tools/Supabase/make-seed.js
// seed.sql을 Supabase SQL Editor에서 실행하면 서버 기획 데이터가 이 저장소의 값으로 맞춰짐 (대시보드에서 고친 값은 덮어씀)
const fs = require('fs');
const path = require('path');

const root = path.join(__dirname, '../..');
const tableDir = path.join(root, 'Assets/07_Data/Resources/Tables');

// 참조되는 표가 먼저 오는 순서. sorted는 행 순서를 sort_order 열에 남기는 표
const tables = [
    { name: 'regions' },
    { name: 'rarities' },
    { name: 'size_grades', sorted: true },
    { name: 'fish', sorted: true },
    { name: 'upgrades', sorted: true },
    { name: 'upgrade_tiers', nullable: ['material_fish_id', 'required_region_id'] },
    { name: 'collection_milestones' },
    { name: 'game_const' },
];

const quote = name => `"${name}"`;
const toColumn = name => name.replace(/[A-Z]/g, c => '_' + c.toLowerCase());

function toLiteral(value) {
    if (value === null || value === undefined) return 'default';
    return typeof value === 'string' ? `'${value.replace(/'/g, "''")}'` : String(value);
}

function toSql({ name, sorted, nullable = [] }) {
    const text = fs.readFileSync(path.join(tableDir, name + '.json'), 'utf8').replace(/^\uFEFF/, '');
    const rows = JSON.parse(text).rows.map((row, i) => {
        const entries = Object.entries(row).map(([k, v]) => [toColumn(k), v]);
        if (sorted) entries.push(['sort_order', i + 1]);
        return Object.fromEntries(entries.filter(([k, v]) => !(nullable.includes(k) && v === '')));
    });
    const columns = [...new Set(rows.flatMap(Object.keys))];
    const values = rows.map(row => `    (${columns.map(c => toLiteral(row[c])).join(', ')})`).join(',\n');
    return `insert into public.${name} (${columns.map(quote).join(', ')}) values\n${values};\n`;
}

const sql = [
    '-- Tools/Supabase/make-seed.js가 만든 파일 (직접 고치지 않음)',
    'begin;\n',
    `truncate ${tables.map(t => 'public.' + t.name).join(', ')};\n`,
    ...tables.map(toSql),
    'commit;\n',
].join('\n');

fs.writeFileSync(path.join(root, 'supabase/seed.sql'), sql);
console.log(`supabase/seed.sql 생성 (${tables.length}개 표)`);
