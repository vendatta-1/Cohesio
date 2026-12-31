import React, { useEffect, useMemo, useState } from 'react';
import { useSelector } from 'react-redux';
import { lmsApi } from '../api/lmsApi';
import { extractApiError } from '../api/axiosClient';
import { CONTENT_BLOCK_TYPE } from '../constants/iamConstants';
import AlertBanner from '../components/common/AlertBanner';
import EmptyState from '../components/common/EmptyState';
import { SkeletonTable } from '../components/common/SkeletonLoader';
import { formatUtc } from '../utils/formatters';

export default function ResourcesHubPage() {
  const { academyId } = useSelector((s) => s.auth);
  const [tab, setTab] = useState('resources'); // resources | schedule
  const [resources, setResources] = useState([]);
  const [sessions, setSessions] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [search, setSearch] = useState('');
  const [typeFilter, setTypeFilter] = useState('ALL');

  useEffect(() => {
    if (!academyId) return;
    let active = true;
    setLoading(true);
    setError(null);

    (async () => {
      try {
        const [coursesRes, offeringsRes] = await Promise.all([
          lmsApi.listPublicCourses(academyId),
          lmsApi.listPublicOfferings(academyId),
        ]);

        const pubCourses = Array.isArray(coursesRes.data) ? coursesRes.data : [];
        const details = await Promise.allSettled(
          pubCourses.map((c) => lmsApi.getPublicCourseDetail(academyId, c.slug))
        );

        const extractedResources = [];
        for (const d of details) {
          if (d.status !== 'fulfilled') continue;
          const courseTitle = d.value.data.course?.title || 'Course';
          for (const sec of d.value.data.sections || []) {
            for (const les of sec.lessons || []) {
              for (const blk of les.blocks || []) {
                if (blk.blockType !== 0 && blk.mediaUrl) {
                  extractedResources.push({
                    id: blk.id,
                    title: blk.title || CONTENT_BLOCK_TYPE[blk.blockType],
                    blockType: blk.blockType,
                    mediaUrl: blk.mediaUrl,
                    courseTitle,
                    lessonTitle: les.title,
                  });
                }
              }
            }
          }
        }

        const pubOfferings = Array.isArray(offeringsRes.data) ? offeringsRes.data : [];
        const cohortEntries = pubOfferings.flatMap((po) =>
          (po.cohorts || []).map((c) => ({ cohort: c, offeringTitle: po.offering.title }))
        );
        const sessionResponses = await Promise.allSettled(
          cohortEntries.map((ce) => lmsApi.listCohortSessions(academyId, ce.cohort.id))
        );

        const extractedSessions = [];
        sessionResponses.forEach((sr, idx) => {
          if (sr.status !== 'fulfilled') return;
          for (const s of sr.value.data || []) {
            extractedSessions.push({
              ...s,
              cohortName: cohortEntries[idx].cohort.name,
              offeringTitle: cohortEntries[idx].offeringTitle,
            });
          }
        });
        extractedSessions.sort((a, b) => new Date(a.startsAtUtc) - new Date(b.startsAtUtc));

        if (active) {
          setResources(extractedResources);
          setSessions(extractedSessions);
        }
      } catch (err) {
        if (active) setError(extractApiError(err));
      } finally {
        if (active) setLoading(false);
      }
    })();

    return () => {
      active = false;
    };
  }, [academyId]);

  const filteredResources = useMemo(() => {
    const q = search.trim().toLowerCase();
    return resources.filter((r) => {
      if (typeFilter !== 'ALL' && String(r.blockType) !== typeFilter) return false;
      if (!q) return true;
      return `${r.title} ${r.courseTitle} ${r.lessonTitle}`.toLowerCase().includes(q);
    });
  }, [resources, search, typeFilter]);

  return (
    <div>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h4 className="fw-bold mb-1">Resources Library &amp; Live Schedule</h4>
          <p className="text-muted small mb-0">
            Browse learning assets from published courses and view all upcoming live cohort sessions.
          </p>
        </div>
        <div className="coh-segmented">
          <button type="button" className={tab === 'resources' ? 'active' : ''} onClick={() => setTab('resources')}>
            <i className="bi bi-folder2-open me-1" /> Resources ({resources.length})
          </button>
          <button type="button" className={tab === 'schedule' ? 'active' : ''} onClick={() => setTab('schedule')}>
            <i className="bi bi-calendar-event me-1" /> Schedule ({sessions.length})
          </button>
        </div>
      </div>

      {error && <AlertBanner error={error} onDismiss={() => setError(null)} />}

      {tab === 'resources' ? (
        <div className="coh-card">
          <div className="coh-card-header flex-wrap">
            <div className="d-flex flex-wrap gap-1">
              <button type="button" className={`btn btn-sm ${typeFilter === 'ALL' ? 'btn-dark' : 'btn-light border text-secondary'}`} onClick={() => setTypeFilter('ALL')}>All</button>
              {[1, 2, 3, 4].map((t) => (
                <button key={t} type="button" className={`btn btn-sm ${typeFilter === String(t) ? 'btn-violet' : 'btn-light border text-secondary'}`} onClick={() => setTypeFilter(String(t))}>
                  {CONTENT_BLOCK_TYPE[t]}
                </button>
              ))}
            </div>
            <input
              type="search"
              className="form-control form-control-sm"
              style={{ maxWidth: 260 }}
              placeholder="Search resources..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          </div>

          {loading ? (
            <SkeletonTable rows={5} cols={4} />
          ) : filteredResources.length === 0 ? (
            <EmptyState
              icon="bi-folder2-open"
              tone="violet"
              title="No published resources yet"
              description="Add Video, Document, Link, or Asset blocks inside published course lessons to populate this library."
            />
          ) : (
            <div className="table-responsive">
              <table className="table coh-table mb-0">
                <thead>
                  <tr>
                    <th>Resource</th>
                    <th>Type</th>
                    <th>Course / Lesson</th>
                    <th className="text-end">Open</th>
                  </tr>
                </thead>
                <tbody>
                  {filteredResources.map((r) => (
                    <tr key={r.id}>
                      <td className="fw-semibold">{r.title}</td>
                      <td>
                        <span className="coh-status-pill coh-status-violet">{CONTENT_BLOCK_TYPE[r.blockType]}</span>
                      </td>
                      <td className="small text-muted">
                        <div className="fw-medium text-dark">{r.courseTitle}</div>
                        <div>{r.lessonTitle}</div>
                      </td>
                      <td className="text-end">
                        <a href={r.mediaUrl} target="_blank" rel="noreferrer" className="btn btn-outline-primary btn-sm">
                          <i className="bi bi-box-arrow-up-right me-1" /> Open
                        </a>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      ) : (
        <div className="coh-card">
          {loading ? (
            <SkeletonTable rows={5} cols={4} />
          ) : sessions.length === 0 ? (
            <EmptyState
              icon="bi-calendar-event"
              tone="amber"
              title="No scheduled sessions"
              description="Live and in-person sessions scheduled inside published cohorts appear here."
            />
          ) : (
            <div className="table-responsive">
              <table className="table coh-table mb-0">
                <thead>
                  <tr>
                    <th>Session</th>
                    <th>Offering / Cohort</th>
                    <th>Start (UTC)</th>
                    <th>Location</th>
                    <th className="text-end">Meeting</th>
                  </tr>
                </thead>
                <tbody>
                  {sessions.map((s) => (
                    <tr key={s.id}>
                      <td className="fw-semibold">{s.title}</td>
                      <td className="small">
                        <div className="fw-medium">{s.offeringTitle}</div>
                        <div className="text-muted">{s.cohortName}</div>
                      </td>
                      <td className="small text-muted tabular-nums">{formatUtc(s.startsAtUtc)}</td>
                      <td className="small text-muted">{s.locationLabel || 'Online'}</td>
                      <td className="text-end">
                        {s.meetingUrl ? (
                          <a href={s.meetingUrl} target="_blank" rel="noreferrer" className="btn btn-teal btn-sm">
                            <i className="bi bi-camera-video me-1" /> Join
                          </a>
                        ) : (
                          <span className="small text-muted">—</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
