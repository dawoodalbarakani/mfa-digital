import * as React from "react";
import { cn } from "@/lib/utils";

const variants = {
  default: "bg-slate-800 text-slate-200",
  success: "bg-emerald-950/70 text-emerald-300",
  warning: "bg-amber-950/70 text-amber-300",
  info: "bg-blue-950/70 text-blue-300",
  destructive: "bg-rose-950/70 text-rose-300"
} as const;

export interface BadgeProps extends React.HTMLAttributes<HTMLSpanElement> {
  variant?: keyof typeof variants;
}

function Badge({ className, variant = "default", ...props }: BadgeProps) {
  return <span data-variant={variant} className={cn("inline-flex items-center rounded-full font-medium", variants[variant], className)} {...props} />;
}
export { Badge };
