import { Component, type ReactNode } from 'react';

/** The last resort, for when the app itself can't start. The router handles pages that fail. Plain HTML, so it can't fail too. */
export class ErrorBoundary extends Component<{ children: ReactNode }, { failed: boolean }> {
  state = { failed: false };

  static getDerivedStateFromError() {
    return { failed: true };
  }

  render() {
    if (!this.state.failed) return this.props.children;
    return (
      <main role="alert">
        <h1>Something went wrong</h1>
        <button onClick={() => window.location.reload()}>Reload</button>
      </main>
    );
  }
}
