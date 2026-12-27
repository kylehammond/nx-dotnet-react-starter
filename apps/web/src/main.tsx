import '@mantine/core/styles.css';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { ErrorBoundary } from './app/ErrorBoundary';
import { createQueryClient } from './app/queryClient';
import { reportError, reportUncaughtErrors } from './shared/api/reportError';

const queryClient = createQueryClient();
reportUncaughtErrors();

createRoot(document.getElementById('root')!, {
  // Errors that a page's error message, or the one below, took care of.
  onCaughtError: (error) => {
    console.error(error);
    reportError(error);
  },
}).render(
  <StrictMode>
    <ErrorBoundary>
      <App queryClient={queryClient} />
    </ErrorBoundary>
  </StrictMode>,
);
