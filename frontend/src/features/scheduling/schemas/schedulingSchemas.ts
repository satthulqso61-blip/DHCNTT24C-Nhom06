import { z } from 'zod';

export const batchCreateScheduleSchema = z
  .object({
    workDate: z.string().min(1, 'Vui lòng chọn ngày làm việc.'),
    startTimeLocal: z.string().regex(/^\d{2}:\d{2}$/, 'Định dạng giờ HH:mm.'),
    endTimeLocal: z.string().regex(/^\d{2}:\d{2}$/, 'Định dạng giờ HH:mm.'),
    slotDurationMinutes: z.coerce
      .number()
      .int()
      .min(10, 'Tối thiểu 10 phút')
      .max(120, 'Tối đa 120 phút'),
  })
  .refine((data) => data.endTimeLocal > data.startTimeLocal, {
    message: 'Giờ kết thúc phải sau giờ bắt đầu.',
    path: ['endTimeLocal'],
  });

export type BatchCreateScheduleFormValues = z.infer<typeof batchCreateScheduleSchema>;
