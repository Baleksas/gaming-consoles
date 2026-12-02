import type { ManufacturerDto } from '@/types/api'
import { request } from './http'

export function getManufacturers(): Promise<ManufacturerDto[]> {
  return request<ManufacturerDto[]>('/manufacturers')
}
