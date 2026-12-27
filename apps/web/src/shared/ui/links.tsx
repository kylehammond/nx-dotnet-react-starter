import { Anchor, NavLink } from '@mantine/core';
import { createLink } from '@tanstack/react-router';

/** Mantine links with type-checked `to` routes. */
export const AnchorLink = createLink(Anchor<'a'>);
export const NavBarLink = createLink(NavLink<'a'>);
