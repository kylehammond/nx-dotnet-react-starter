import { screen } from '@testing-library/react';
import { renderWithProviders } from '../../shared/test/render';
import { HomePage } from './HomePage';

describe('HomePage', () => {
  it('renders the welcome heading', () => {
    renderWithProviders(<HomePage />);
    expect(screen.getByRole('heading', { name: 'Welcome' })).toBeInTheDocument();
  });
});
