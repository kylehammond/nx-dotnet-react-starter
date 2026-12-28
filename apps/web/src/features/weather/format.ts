/** The API speaks Celsius. The United States reads Fahrenheit. */
export function formatTemperature(celsius: number, locale = navigator.language) {
  return locale.endsWith('-US') ? `${Math.round((celsius * 9) / 5 + 32)}°F` : `${Math.round(celsius)}°C`;
}

/** `date` is a day where the place is, so read it as a plain date without a time zone. */
export const formatDay = (date: string) =>
  new Date(`${date}T00:00:00`).toLocaleDateString(undefined, { weekday: 'short' });

export const placeName = (place: { name: string; region?: string | null; country?: string | null }) =>
  [...new Set([place.name, place.region, place.country])].filter(Boolean).join(', ');
