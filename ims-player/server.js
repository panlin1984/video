/**
 * IMS Player — Server-side proxy
 *
 * Stores VideoHub API key securely on the server.
 * Never exposes the key to the browser.
 *
 * Usage:
 *   1. Edit the API_KEY and VIDEOHUB_URL below
 *   2. node server.js
 *   3. Open http://localhost:5000
 */

const http = require('http');
const fs = require('fs');
const path = require('path');

// ===== CONFIG — Edit these =====
const API_KEY = '0037ac54a44a4832ba05f3e09b0805730c6894a86a6c4a09';
const VIDEOHUB_URL = 'http://localhost:5280';
const PORT = 5000;
// ================================

const MIME = {
  '.html': 'text/html; charset=utf-8',
  '.js':   'application/javascript',
  '.css':  'text/css',
  '.json': 'application/json',
  '.png':  'image/png',
  '.jpg':  'image/jpeg',
  '.svg':  'image/svg+xml',
  '.ico':  'image/x-icon',
};

function serveStatic(res, filePath) {
  const ext = path.extname(filePath);
  const contentType = MIME[ext] || 'application/octet-stream';
  try {
    const data = fs.readFileSync(filePath);
    res.writeHead(200, { 'Content-Type': contentType, 'Cache-Control': 'no-cache' });
    res.end(data);
  } catch {
    res.writeHead(404);
    res.end('Not Found');
  }
}

function proxyVideoHub(url, res) {
  const options = new URL(url);
  const req = http.get({
    hostname: options.hostname,
    port: options.port,
    path: options.pathname + options.search,
    timeout: 15000,
    headers: { 'Accept': 'application/json' }
  }, (proxyRes) => {
    let body = '';
    proxyRes.on('data', chunk => body += chunk);
    proxyRes.on('end', () => {
      res.writeHead(proxyRes.statusCode, {
        'Content-Type': 'application/json; charset=utf-8',
        'Access-Control-Allow-Origin': '*'
      });
      res.end(body);
    });
  });
  req.on('error', (err) => {
    res.writeHead(502, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({ error: `VideoHub unreachable: ${err.message}` }));
  });
  req.end();
}

const server = http.createServer((req, res) => {
  const url = new URL(req.url, `http://localhost:${PORT}`);

  // API proxy — server-side API key
  if (url.pathname.startsWith('/api/video/')) {
    const videoId = url.pathname.split('/').pop();
    if (!videoId || videoId.length < 10) {
      res.writeHead(400, { 'Content-Type': 'application/json' });
      res.end(JSON.stringify({ error: 'Invalid video ID' }));
      return;
    }
    const target = `${VIDEOHUB_URL}/api/player/video/${encodeURIComponent(videoId)}?apikey=${encodeURIComponent(API_KEY)}`;
    proxyVideoHub(target, res);
    return;
  }

  // Health check
  if (url.pathname === '/api/health') {
    res.writeHead(200, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({ status: 'OK', hasApiKey: API_KEY.length > 10 }));
    return;
  }

  // Static files from wwwroot/
  let filePath = path.join(__dirname, 'wwwroot', url.pathname === '/' ? 'index.html' : url.pathname);
  serveStatic(res, filePath);
});

server.listen(PORT, () => {
  console.log(`IMS Player running at http://localhost:${PORT}`);
  console.log(`VideoHub: ${VIDEOHUB_URL}`);
  console.log(`API Key ${API_KEY.length > 10 ? 'configured' : 'NOT configured — edit ims-player/server.js'}`);
});
