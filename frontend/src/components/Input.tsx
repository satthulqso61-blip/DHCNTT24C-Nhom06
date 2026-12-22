import { forwardRef, useId, useState, type InputHTMLAttributes } from 'react';
import { Eye, EyeOff } from 'lucide-react';
import { cn } from '@/lib/cn';

type InputSize = 'md' | 'lg';

interface InputProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'size'> {
  label?: string;
  error?: string;
  hint?: string;
  inputSize?: InputSize;
  enablePasswordToggle?: boolean;
}

const INPUT_SIZE_CLASSES: Record<InputSize, string> = {
  md: 'px-3.5 py-2 text-sm',
  lg: 'px-4 py-3 text-base',
};

const LABEL_SIZE_CLASSES: Record<InputSize, string> = {
  md: 'text-sm',
  lg: 'text-base',
};

export const Input = forwardRef<HTMLInputElement, InputProps>(function Input(
  {
    label,
    error,
    hint,
    id,
    type = 'text',
    inputSize = 'md',
    enablePasswordToggle = true,
    className,
    ...props
  },
  ref,
) {
  const generatedId = useId();
  const inputId = id ?? generatedId;
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);

  const isPasswordField = type === 'password' && enablePasswordToggle;
  const resolvedType = isPasswordField && isPasswordVisible ? 'text' : type;

  return (
    <div className="space-y-1.5">
      {label ? (
        <label
          htmlFor={inputId}
          className={cn('block font-medium text-slate-700', LABEL_SIZE_CLASSES[inputSize])}
        >
          {label}
          {props.required ? <span className="ml-1 text-rose-500">*</span> : null}
        </label>
      ) : null}

      <div className="relative">
        <input
          ref={ref}
          id={inputId}
          type={resolvedType}
          aria-invalid={Boolean(error)}
          className={cn(
            'block w-full rounded-xl border bg-white text-slate-900 placeholder:text-slate-400 transition-colors focus:ring-2 focus:outline-none disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-500',
            INPUT_SIZE_CLASSES[inputSize],
            isPasswordField && 'pr-11',
            error
              ? 'border-rose-500 focus:border-rose-500 focus:ring-rose-200'
              : 'border-slate-300 focus:border-teal-600 focus:ring-teal-100',
            className,
          )}
          {...props}
        />

        {isPasswordField ? (
          <button
            type="button"
            onClick={() => setIsPasswordVisible((prev) => !prev)}
            aria-label={isPasswordVisible ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
            aria-pressed={isPasswordVisible}
            className="absolute inset-y-0 right-0 flex cursor-pointer items-center px-3.5 text-slate-400 transition-colors hover:text-slate-700 focus-visible:text-teal-700 focus-visible:outline-none"
          >
            {isPasswordVisible ? (
              <EyeOff className="h-5 w-5" aria-hidden="true" />
            ) : (
              <Eye className="h-5 w-5" aria-hidden="true" />
            )}
          </button>
        ) : null}
      </div>

      {error ? (
        <p className="text-xs font-medium text-rose-600" role="alert">
          {error}
        </p>
      ) : hint ? (
        <p className="text-xs text-slate-500">{hint}</p>
      ) : null}
    </div>
  );
});
