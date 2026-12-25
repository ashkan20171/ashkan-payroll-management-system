import { describe, expect, it } from 'vitest';
import { render, screen } from '@testing-library/react';
import App from './App';

describe('Ashkan Payroll shell', () => {
  it('renders the Persian-first dashboard', () => {
    render(<App />);
    expect(screen.getByText(/داشبورد/)).toBeInTheDocument();
    expect(screen.getByText(/تعداد کارکنان/)).toBeInTheDocument();
  });
});
