// 개발용 가짜 서버 (기획서 10-3 API). 데이터는 메모리에만 있어 끄면 사라짐. 실제 서비스용이 아님
// 실행: node Tools/DevServer/server.js [--maintenance] [--port 8787]
const http = require('http');
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const args = process.argv.slice(2);
const port = args.includes('--port') ? Number(args[args.indexOf('--port') + 1]) : 8787;
const maintenance = args.includes('--maintenance');
const tableDir = path.join(__dirname, '../../Assets/07_Data/Resources/Tables');
const ACCESS_LIFETIME = 15 * 60 * 1000;
const MAX_BODY = 1024 * 1024;

const users = new Map(); // 소문자 loginId → { userId, loginId, salt, hash }
const access = new Map(); // 액세스 토큰 → { userId, expires }
const refresh = new Map(); // 리프레시 토큰 → user
const saves = new Map(); // userId → { revision, saveId, data }

class Fail extends Error {
    constructor(status, message) { super(message); this.status = status; }
}

const token = () => crypto.randomBytes(32).toString('hex');
const hashPassword = (password, salt) => crypto.scryptSync(password, salt, 32);

function issue(user, refreshToken = token()) {
    const accessToken = token();
    access.set(accessToken, { userId: user.userId, expires: Date.now() + ACCESS_LIFETIME });
    refresh.set(refreshToken, user);
    return { userId: user.userId, loginId: user.loginId, accessToken, refreshToken };
}

function readTables() {
    const tables = fs.readdirSync(tableDir).filter(f => f.endsWith('.json')).sort()
        .map(f => ({ name: f.slice(0, -5), json: fs.readFileSync(path.join(tableDir, f), 'utf8').replace(/^\uFEFF/, '') }));
    const version = crypto.createHash('sha256').update(JSON.stringify(tables)).digest('hex').slice(0, 12);
    return { version, tables };
}

function authorize(req) {
    const entry = access.get((req.headers.authorization || '').replace(/^Bearer /, ''));
    if (!entry || entry.expires < Date.now()) throw new Fail(401, 'token expired');
    return entry.userId;
}

const routes = {
    'GET /tables/version': () => ({ version: readTables().version }),
    'GET /tables': () => readTables(),
    'POST /auth/signup': (req, { loginId, password }) => {
        if (!/^[A-Za-z0-9_]{4,20}$/.test(loginId || '') || typeof password !== 'string'
            || password.length < 8 || password.length > 64) throw new Fail(400, 'invalid id or password');
        const key = loginId.toLowerCase();
        if (users.has(key)) throw new Fail(409, 'id already exists');
        const salt = crypto.randomBytes(16);
        const user = { userId: 'u_' + crypto.randomUUID(), loginId, salt, hash: hashPassword(password, salt) };
        users.set(key, user);
        return issue(user);
    },
    'POST /auth/login': (req, { loginId, password }) => {
        const user = users.get(String(loginId).toLowerCase());
        if (!user || !crypto.timingSafeEqual(user.hash, hashPassword(String(password), user.salt)))
            throw new Fail(401, 'wrong id or password');
        return issue(user);
    },
    'POST /auth/refresh': (req, { refreshToken }) => {
        const user = refresh.get(refreshToken);
        if (!user) throw new Fail(401, 'refresh token expired');
        return issue(user, refreshToken);
    },
    'GET /user/data': req => saves.get(authorize(req)) || { revision: 0, saveId: '', data: '' },
    'PUT /user/data': (req, { revision, saveId, data }) => {
        const userId = authorize(req);
        const current = saves.get(userId) || { revision: 0, saveId: '' };
        // 응답을 못 받아 다시 보낸 같은 저장이면 그대로 성공
        if (saveId && saveId === current.saveId) return { revision: current.revision, saveId };
        if (revision !== current.revision) throw new Fail(409, 'saved from another device');
        if (typeof data !== 'string' || !data) throw new Fail(400, 'empty data');
        saves.set(userId, { revision: current.revision + 1, saveId, data });
        return { revision: current.revision + 1, saveId };
    },
};

http.createServer((req, res) => {
    const chunks = [];
    let size = 0;
    req.on('data', chunk => {
        size += chunk.length;
        if (size > MAX_BODY) req.destroy(); else chunks.push(chunk);
    });
    req.on('end', () => {
        const name = `${req.method} ${req.url}`;
        let status = 200;
        let body;
        try {
            if (maintenance) throw new Fail(503, 'maintenance');
            if (!Object.hasOwn(routes, name)) throw new Fail(404, 'not found');
            let input = {};
            if (size) {
                try { input = JSON.parse(Buffer.concat(chunks)) || {}; } catch { throw new Fail(400, 'invalid json'); }
            }
            body = routes[name](req, input);
        } catch (e) {
            status = e instanceof Fail ? e.status : 500;
            body = { message: e instanceof Fail ? e.message : 'server error' };
            if (status === 500) console.error(e);
        }
        console.log(status, name);
        res.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8' });
        res.end(JSON.stringify(body));
    });
}).listen(port, '127.0.0.1', () => console.log(`DevServer http://127.0.0.1:${port}${maintenance ? ' (점검 중)' : ''}`));
