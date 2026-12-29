"use client";
import * as React from "react";
import { Slot } from "@radix-ui/react-slot";
import { cva, type VariantProps } from "class-variance-authority";
import { cn } from "@/lib/utils";
const variants=cva("inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-xl text-sm font-semibold transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--ring)] disabled:pointer-events-none disabled:opacity-50",{variants:{variant:{default:"bg-[var(--primary)] text-[var(--primary-foreground)] hover:brightness-110",secondary:"bg-[var(--secondary)] text-[var(--foreground)] hover:bg-[var(--accent)]",ghost:"text-[var(--muted-foreground)] hover:bg-[var(--accent)]",outline:"border border-[var(--border)] bg-transparent hover:bg-[var(--accent)]"},size:{default:"h-10 px-4",sm:"h-8 rounded-lg px-3 text-xs",icon:"size-10"}},defaultVariants:{variant:"default",size:"default"}});
export interface ButtonProps extends React.ButtonHTMLAttributes<HTMLButtonElement>,VariantProps<typeof variants>{asChild?:boolean}
export const Button=React.forwardRef<HTMLButtonElement,ButtonProps>(({className,variant,size,asChild=false,...props},ref)=>{const Comp=asChild?Slot:"button";return <Comp ref={ref} className={cn(variants({variant,size}),className)} {...props}/>});Button.displayName="Button";
