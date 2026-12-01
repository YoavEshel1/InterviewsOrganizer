import { DestroyRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { ConfirmationService } from './confirmation-dialog/confirmation.service';
import { WorkspaceChangesService } from './workspace-changes.service';

describe('WorkspaceChangesService', () => {
  it('keeps unsaved data on cancel and discards it only after confirmation', async () => {
    const confirmations = { confirm: vi.fn().mockResolvedValueOnce(false).mockResolvedValueOnce(true) };
    TestBed.configureTestingModule({ providers: [{ provide: ConfirmationService, useValue: confirmations }] });
    const service = TestBed.inject(WorkspaceChangesService);
    const discard = vi.fn();
    const destroyRef = TestBed.inject(DestroyRef);
    service.register({ isDirty: () => true, discard }, destroyRef);
    expect(await service.confirmDiscard()).toBe(false);
    expect(discard).not.toHaveBeenCalled();
    expect(await service.confirmDiscard()).toBe(true);
    expect(discard).toHaveBeenCalledOnce();
  });

  it('requests a native beforeunload prompt while a form is dirty', () => {
    TestBed.configureTestingModule({ providers: [{ provide: ConfirmationService, useValue: { confirm: vi.fn() } }] });
    const service = TestBed.inject(WorkspaceChangesService);
    let dirty = true;
    service.register({ isDirty: () => dirty, discard: () => { dirty = false; } }, TestBed.inject(DestroyRef));
    const event = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(event);
    expect(event.defaultPrevented).toBe(true);
    dirty = false;
    const cleanEvent = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(cleanEvent);
    expect(cleanEvent.defaultPrevented).toBe(false);
  });

  it('does not discard an in-flight save', async () => {
    const confirmations = { confirm: vi.fn().mockResolvedValue(true) };
    TestBed.configureTestingModule({ providers: [{ provide: ConfirmationService, useValue: confirmations }] });
    const service = TestBed.inject(WorkspaceChangesService);
    const discard = vi.fn();
    service.register({ isDirty: () => true, isBusy: () => true, discard }, TestBed.inject(DestroyRef));
    expect(await service.confirmDiscard()).toBe(false);
    expect(discard).not.toHaveBeenCalled();
    expect(confirmations.confirm).toHaveBeenCalledOnce();
  });
});
