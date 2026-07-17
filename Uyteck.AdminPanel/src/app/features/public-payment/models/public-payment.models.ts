// ============================================================
// public-payment.models.ts – mirrors backend Public order-status + payment-initiation DTOs
// ============================================================

export interface PublicOrderStatusItemDto {
    name: string;
    quantity: number;
    kitchenStatus: string;
}

export interface PublicOrderStatusDto {
    id: number;
    orderNumber: string;
    status: string;
    paymentStatus: string;
    totalAmount: number;
    items: PublicOrderStatusItemDto[];
}

export interface PublicInitiatePaymentDto {
    gateway: string;
}

export interface PublicInitiatePaymentResultDto {
    success: boolean;
    redirectUrl: string | null;
    message: string | null;
}

/** The 4 gateways wired in Phase 13 — matches PaymentGatewayService.SupportedGateways on the backend. */
export const PAYMENT_GATEWAYS: { value: string; label: string; icon: string }[] = [
    { value: 'BKASH',      label: 'bKash',      icon: 'pi pi-mobile' },
    { value: 'SSLCOMMERZ', label: 'SSLCommerz', icon: 'pi pi-credit-card' },
    { value: 'STRIPE',     label: 'Stripe',      icon: 'pi pi-credit-card' },
    { value: 'PAYPAL',     label: 'PayPal',      icon: 'pi pi-wallet' }
];
