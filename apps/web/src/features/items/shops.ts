/** Where to look for an item. We only make links: the app never contacts a shop. */
const shops: { name: string; search: (words: string) => string }[] = [
  { name: 'Amazon', search: (words) => `https://www.amazon.com/s?k=${words}` },
  { name: 'Apple', search: (words) => `https://www.apple.com/us/search/${words}` },
  { name: 'Best Buy', search: (words) => `https://www.bestbuy.com/site/searchpage.jsp?st=${words}` },
  { name: 'B&H', search: (words) => `https://www.bhphotovideo.com/c/search?q=${words}` },
  { name: 'eBay', search: (words) => `https://www.ebay.com/sch/i.html?_nkw=${words}` },
  { name: 'Target', search: (words) => `https://www.target.com/s?searchTerm=${words}` },
  { name: 'Walmart', search: (words) => `https://www.walmart.com/search?q=${words}` },
];

export const shopSearches = (text: string) =>
  shops.map(({ name, search }) => ({ name, url: search(encodeURIComponent(text)) }));

/** The link, if that's all the text is. Anything but a web address is just text, so it can never run as a script. */
export function webLink(text: string) {
  if (!/^https?:\/\/\S+$/i.test(text) || !URL.canParse(text)) return null;
  return new URL(text);
}
