import { Construction } from 'lucide-react';
import { Badge } from '@/components/Badge';

interface PlaceholderPageProps {
  title: string;
  ownerRole: string;
  milestone: string;
  description: string;
}

export function PlaceholderPage({
  title,
  ownerRole,
  milestone,
  description,
}: PlaceholderPageProps) {
  return (
    <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-10 text-center shadow-xs">
      <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-2xl bg-teal-50 text-teal-600">
        <Construction className="h-6 w-6" />
      </div>
      <div className="mt-4 flex items-center justify-center gap-2">
        <Badge tone="teal">{ownerRole}</Badge>
        <Badge tone="slate">Kế hoạch {milestone}</Badge>
      </div>
      <h1 className="mt-3 text-xl font-bold text-slate-900">{title}</h1>
      <p className="mx-auto mt-2 max-w-md text-sm text-slate-600">{description}</p>
    </div>
  );
}
