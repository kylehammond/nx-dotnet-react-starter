import { formatDay, formatTemperature, placeName } from './format';

it('uses the units people expect', () => {
  expect(formatTemperature(3.9, 'en-GB')).toBe('4°C');
  expect(formatTemperature(-40, 'en-US')).toBe('-40°F');
  expect(formatTemperature(20, 'en-US')).toBe('68°F');
});

it('keeps the date the place is on', () => {
  expect(formatDay('2026-12-27')).toBe('Sun');
});

it('leaves out missing and repeated parts of a name', () => {
  expect(placeName({ name: 'Oslo', region: 'Oslo', country: 'Norway' })).toBe('Oslo, Norway');
  expect(placeName({ name: 'Atlantis', region: null })).toBe('Atlantis');
});
