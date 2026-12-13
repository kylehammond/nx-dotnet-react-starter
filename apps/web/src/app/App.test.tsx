import { screen } from '@testing-library/react';
import { renderWithProviders } from '../shared/test/render';
import { App } from './App';

describe('App shell', () => {
  it('renders header, health badge and home page', () => {
    renderWithProviders(<App />);
    expect(screen.getByRole('heading', { name: 'Claude Code Test' })).toBeInTheDocument();
    expect(screen.getByText('API: not connected')).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Welcome' })).toBeInTheDocument();
  });
});
