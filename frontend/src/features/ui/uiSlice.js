import { createSlice } from '@reduxjs/toolkit';

let nextToastId = 1;

const uiSlice = createSlice({
  name: 'ui',
  initialState: {
    toasts: [],
  },
  reducers: {
    pushToast(state, action) {
      state.toasts.push({
        id: nextToastId++,
        variant: action.payload.variant || 'success',
        title: action.payload.title || '',
        message: action.payload.message || '',
        correlationId: action.payload.correlationId || null,
      });
      if (state.toasts.length > 4) state.toasts.shift();
    },
    dismissToast(state, action) {
      state.toasts = state.toasts.filter((t) => t.id !== action.payload);
    },
  },
});

export const { pushToast, dismissToast } = uiSlice.actions;
export default uiSlice.reducer;
