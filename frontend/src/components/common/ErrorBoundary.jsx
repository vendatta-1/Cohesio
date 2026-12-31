import React from 'react';

export default class ErrorBoundary extends React.Component {
  constructor(props) {
    super(props);
    this.state = { hasError: false, errorMessage: '' };
  }

  static getDerivedStateFromError(error) {
    return { hasError: true, errorMessage: error?.message || 'Unexpected rendering error.' };
  }

  componentDidCatch(error, info) {
    if (import.meta.env.DEV) {
      console.error('Cohesio UI ErrorBoundary:', error, info);
    }
  }

  render() {
    if (this.state.hasError) {
      return (
        <div className="coh-card p-5 text-center coh-page-enter">
          <div className="coh-module-badge crimson mx-auto mb-3" style={{ width: 52, height: 52 }}>
            <i className="bi bi-exclamation-triangle" />
          </div>
          <h5 className="fw-bold mb-2">Something went wrong rendering this view</h5>
          <p className="small text-muted mb-3">{this.state.errorMessage}</p>
          <button
            type="button"
            className="btn btn-primary btn-sm px-3"
            onClick={() => {
              this.setState({ hasError: false, errorMessage: '' });
              window.location.reload();
            }}
          >
            Reload View
          </button>
        </div>
      );
    }
    return this.props.children;
  }
}
