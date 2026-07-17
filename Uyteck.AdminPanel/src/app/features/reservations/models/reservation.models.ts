// ============================================================
// reservation.models.ts – mirrors backend Reservation DTOs
// ============================================================

export type ReservationStatus = 'PENDING' | 'CONFIRMED' | 'ARRIVED' | 'CANCELLED' | 'NO_SHOW';

export const RESERVATION_STATUS_OPTIONS: { label: string; value: ReservationStatus }[] = [
    { label: 'Pending',   value: 'PENDING' },
    { label: 'Confirmed', value: 'CONFIRMED' },
    { label: 'Arrived',   value: 'ARRIVED' },
    { label: 'Cancelled', value: 'CANCELLED' },
    { label: 'No Show',   value: 'NO_SHOW' }
];

export interface ReservationDto {
    id: number;
    customerName: string;
    phone: string;
    reservationDateTime: string;
    guests: number;
    notes: string | null;
    status: ReservationStatus;
    tableId: number | null;
    tableNumber: string | null;
    branchId: number;
    branchName: string | null;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateReservationDto {
    customerName: string;
    phone: string;
    reservationDateTime: string;
    guests: number;
    notes?: string;
    status: ReservationStatus;
    tableId?: number | null;
    branchId: number;
}

export interface ReservationFilterDto {
    search?: string;
    branchId?: number | null;
    status?: string | null;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export interface UpdateReservationStatusDto {
    status: ReservationStatus;
}
