import { Injectable, signal } from '@angular/core';

export interface ToastMessage {
  id: string;
  title: string;
  message?: string;
  variant: 'success' | 'info' | 'warning' | 'danger';
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly _toasts = signal<ToastMessage[]>([]);
  readonly toasts = this._toasts.asReadonly();

  show(title: string, message?: string, variant: ToastMessage['variant'] = 'info', durationMs = 3500): void {
    const id = `${Date.now()}-${Math.random().toString(36).slice(2, 6)}`;
    this._toasts.update((list) => [...list, { id, title, message, variant }]);
    setTimeout(() => this.dismiss(id), durationMs);
  }

  success(title: string, message?: string): void {
    this.show(title, message, 'success');
  }

  info(title: string, message?: string): void {
    this.show(title, message, 'info');
  }

  warning(title: string, message?: string): void {
    this.show(title, message, 'warning');
  }

  error(title: string, message?: string): void {
    this.show(title, message, 'danger');
  }

  dismiss(id: string): void {
    this._toasts.update((list) => list.filter((t) => t.id !== id));
  }
}
