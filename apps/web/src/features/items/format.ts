import { webLink } from './shops';

export const formatPrice = (dollars: number) =>
  dollars.toLocaleString('en-US', { style: 'currency', currency: 'USD' });

/** Links are long, so show only where they lead. */
export function itemName(text: string) {
  const link = webLink(text);
  return link ? `${link.hostname.replace(/^www\./, '')}${link.pathname.replace(/\/$/, '')}` : text;
}
