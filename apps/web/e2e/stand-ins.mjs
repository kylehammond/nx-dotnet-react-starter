// Stands in for GitHub and Open-Meteo in the browser tests. GitHub's sign-in page offers several people, so tests that run
// at the same time can use one each.
import { createServer } from 'node:http';
import { text } from 'node:stream/consumers';

const json = (res, body) => res.writeHead(200, { 'Content-Type': 'application/json' }).end(JSON.stringify(body));

const people = { octocat: 1, hubot: 2, mona: 3, monalisa: 4 };

createServer(async (req, res) => {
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
          `<h1>Fake GitHub</h1><a href="${back({ code: 'octocat' })}">Authorize</a> <a href="${back({ code: 'hubot' })}">Authorize as hubot</a> <a href="${back({ code: 'mona' })}">Authorize as mona</a> <a href="${back({ code: 'monalisa' })}">Authorize as monalisa</a> <a href="${back({ error: 'access_denied' })}">Cancel</a>`,
        );
    }
    case '/login/oauth/access_token':
      return json(res, { access_token: new URLSearchParams(await text(req)).get('code'), token_type: 'bearer' });
    case '/user': {
      const login = req.headers.authorization.split(' ')[1];
      return json(res, { id: people[login], login });
    }
    case '/v1/search':
      return json(res, { results: [{ name: 'Oslo', latitude: 59.91, longitude: 10.75, country: 'Norway', admin1: 'Oslo' }] });
    case '/v1/forecast':
      return json(res, {
        current: { temperature_2m: 3.9, weather_code: 51 },
        daily: { time: ['2026-12-27'], weather_code: [63], temperature_2m_max: [7.9], temperature_2m_min: [3.4] },
      });
    default:
      return res.writeHead(404).end();
  }
}).listen(Number(process.env.PORT));
