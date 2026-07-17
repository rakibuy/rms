import { notFound } from 'next/navigation';
import OrderStatusTracker from '@/components/OrderStatusTracker';

export default async function OrderConfirmationPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const orderId = Number(id);

  if (!Number.isFinite(orderId) || orderId <= 0) {
    notFound();
  }

  return <OrderStatusTracker orderId={orderId} />;
}
