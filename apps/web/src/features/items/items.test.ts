import { formatPrice, itemName } from './format';
import { shopSearches, webLink } from './shops';

it('puts the whole text in every search, whatever characters it has', () => {
  const searches = shopSearches('Black & Decker 1/2" drill #2');
  expect(searches).toHaveLength(7);
  for (const { url } of searches) expect(url).toContain('Black%20%26%20Decker%201%2F2%22%20drill%20%232');
});

it('only treats web addresses as links', () => {
  expect(webLink('https://example.com/p/1?x=2')?.href).toBe('https://example.com/p/1?x=2');
  for (const text of ['AirPods Pro 3', 'javascript:alert(1)', 'data:text/html,x', 'https://', 'see https://example.com'])
    expect(webLink(text)).toBeNull();
});

it('shortens links and leaves other names alone', () => {
  expect(itemName('https://www.example.com/drills/dcd771c2/?ref=abc')).toBe('example.com/drills/dcd771c2');
  expect(itemName('WH1000XM5/B')).toBe('WH1000XM5/B');
});

it('shows prices in dollars', () => {
  expect(formatPrice(1299.5)).toBe('$1,299.50');
});
