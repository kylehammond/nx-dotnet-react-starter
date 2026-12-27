// Stands in for GitHub's sign-in in the browser tests: a page to approve or cancel, and the two calls the API makes.
import { createServer } from 'node:http';

const json = (res, body) => res.writeHead(200, { 'Content-Type': 'application/json' }).end(JSON.stringify(body));

createServer((req, res) => {
  const { pathname, searchParams } = new URL(req.url, 'http://localhost');
  switch (pathname) {
    case '/health':
      return json(res, { status: 'ok' });
    case '/login/oauth/authorize': {
      const back = (result) => {
        const url = new URL(searchParams.get('redirect_uri'));
        url.search = new URLSearchParams({ ...result, state: searchParams.get('state') });
        return url.href.replaceAll('&', '&amp;');
      };
      return res
        .writeHead(200, { 'Content-Type': 'text/html' })
        .end(
          `<h1>Fake GitHub</h1><a href="${back({ code: 'e2e' })}">Authorize</a> <a href="${back({ error: 'access_denied' })}">Cancel</a>`,
        );
    }
    case '/login/oauth/access_token':
      return json(res, { access_token: 'e2e-token', token_type: 'bearer' });
    case '/user':
      return json(res, { id: 1, login: 'octocat' });
    default:
      return res.writeHead(404).end();
  }
}).listen(Number(process.env.PORT));
