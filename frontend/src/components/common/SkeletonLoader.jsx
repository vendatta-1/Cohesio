import React from 'react';

export function SkeletonKpiRow({ count = 4 }) {
  return (
    <div className="row g-3">
      {Array.from({ length: count }).map((_, i) => (
        <div key={i} className="col-sm-6 col-xl-3">
          <div className="coh-kpi-card">
            <div className="coh-shimmer mb-2" style={{ width: '48%', height: 12 }} />
            <div className="coh-shimmer mb-2" style={{ width: '36%', height: 28 }} />
            <div className="coh-shimmer" style={{ width: '65%', height: 11 }} />
          </div>
        </div>
      ))}
    </div>
  );
}

export function SkeletonTable({ rows = 5, cols = 5 }) {
  return (
    <div className="p-3">
      {Array.from({ length: rows }).map((_, r) => (
        <div key={r} className="d-flex align-items-center gap-3 py-2 border-bottom border-light">
          {Array.from({ length: cols }).map((__, c) => (
            <div
              key={c}
              className="coh-shimmer"
              style={{
                height: 14,
                flex: c === 0 ? 2 : 1,
                opacity: 1 - r * 0.1,
              }}
            />
          ))}
        </div>
      ))}
    </div>
  );
}

export function SkeletonCards({ count = 6, colClass = 'col-md-6 col-xl-4' }) {
  return (
    <div className="row g-3">
      {Array.from({ length: count }).map((_, i) => (
        <div key={i} className={colClass}>
          <div className="coh-card overflow-hidden">
            <div className="coh-shimmer" style={{ height: 100, borderRadius: 0 }} />
            <div className="p-3">
              <div className="coh-shimmer mb-2" style={{ width: '70%', height: 18 }} />
              <div className="coh-shimmer mb-3" style={{ width: '92%', height: 12 }} />
              <div className="coh-shimmer" style={{ width: '45%', height: 26 }} />
            </div>
          </div>
        </div>
      ))}
    </div>
  );
}

export function PageLoadingFallback() {
  return (
    <div className="coh-page-enter d-flex flex-column gap-3">
      <div className="coh-shimmer" style={{ width: 220, height: 26 }} />
      <SkeletonKpiRow count={4} />
      <div className="coh-card">
        <SkeletonTable rows={5} cols={5} />
      </div>
    </div>
  );
}
