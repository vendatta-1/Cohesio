import React, { useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import AppModal from '../common/AppModal';
import { createRoleThunk } from '../../features/roles/rolesSlice';
import { IDENTITY_CONTEXTS } from '../../constants/iamConstants';

export default function CreateRoleModal({ open, onClose }) {
  const dispatch = useDispatch();
  const { context } = useSelector((s) => s.auth);
  const { submitting } = useSelector((s) => s.roles);
  const ctxMeta = IDENTITY_CONTEXTS[context];

  const [name, setName] = useState('');
  const [code, setCode] = useState('');
  const [codeTouched, setCodeTouched] = useState(false);
  const [description, setDescription] = useState('');

  const slugify = (val) =>
    val
      .toLowerCase()
      .replace(/[^a-z0-9]+/g, '_')
      .replace(/^_|_$/g, '');

  const handleNameChange = (val) => {
    setName(val);
    if (!codeTouched) {
      setCode(slugify(val));
    }
  };

  const reset = () => {
    setName('');
    setCode('');
    setCodeTouched(false);
    setDescription('');
  };

  const handleClose = () => {
    reset();
    onClose?.();
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    const res = await dispatch(
      createRoleThunk({
        code: code.trim(),
        name: name.trim(),
        description: description.trim(),
      })
    );
    if (createRoleThunk.fulfilled.match(res)) {
      handleClose();
    }
  };

  return (
    <AppModal
      open={open}
      title={`Create ${ctxMeta.label} Role`}
      subtitle="Define a custom role, then toggle its exact permissions in the Permission Matrix."
      onClose={handleClose}
      size="md"
    >
      <form onSubmit={handleSubmit}>
        <div className="mb-3">
          <label className="form-label small fw-semibold">Role Name</label>
          <input
            type="text"
            className="form-control form-control-sm"
            placeholder="e.g. Role Auditor (Read & Create Only)"
            value={name}
            onChange={(e) => handleNameChange(e.target.value)}
            required
          />
        </div>

        <div className="mb-3">
          <label className="form-label small fw-semibold">Machine Code</label>
          <input
            type="text"
            className="form-control form-control-sm font-mono"
            placeholder="e.g. role_auditor"
            value={code}
            onChange={(e) => {
              setCodeTouched(true);
              setCode(e.target.value);
            }}
            required
          />
          <div className="form-text small">
            Starts with a lowercase letter; lowercase letters, digits, hyphens, or underscores (2–100 chars).
          </div>
        </div>

        <div className="mb-4">
          <label className="form-label small fw-semibold">Description</label>
          <textarea
            className="form-control form-control-sm"
            rows="2"
            placeholder="Describe what operators holding this role are allowed to do..."
            value={description}
            onChange={(e) => setDescription(e.target.value)}
            maxLength={500}
            required
          />
        </div>

        <div className="d-flex justify-content-end gap-2 pt-2 border-top">
          <button type="button" className="btn btn-light border btn-sm" onClick={handleClose}>
            Cancel
          </button>
          <button
            type="submit"
            className="btn btn-primary btn-sm px-3"
            disabled={submitting || !name.trim() || !code.trim() || !description.trim()}
          >
            {submitting ? 'Creating...' : 'Create Role'}
          </button>
        </div>
      </form>
    </AppModal>
  );
}
