import { NavLink } from '@mantine/core';
import { createLink } from '@tanstack/react-router';

/** Mantine link with type-checked `to` routes. */
export const NavBarLink = createLink(NavLink<'a'>);
