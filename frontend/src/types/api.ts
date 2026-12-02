// Mirrors the API's DTOs (backend/src/RetroConsoles.Api/Contracts).

export type SortDirection = 'asc' | 'desc'

// Query-string parameters of the list endpoints; sort keys are the DTOs' JSON names.
export interface ListQuery {
  search?: string
  sort?: string
  dir?: SortDirection
}

export interface ConsoleListQuery extends ListQuery {
  // Passed through from the URL unparsed so the API reports an invalid value as a 400.
  manufacturerId?: string
}

export interface ManufacturerDto {
  id: number
  name: string
  country: string
  headquartersCity: string
  foundedYear: number
  latitude: number
  longitude: number
}

// Nulls let the API report missing required numeric values instead of accepting defaults.
export interface ManufacturerRequest {
  name: string
  country: string
  headquartersCity: string
  foundedYear: number | null
  latitude: number | null
  longitude: number | null
}

export interface ConsoleDto {
  id: number
  name: string
  manufacturerId: number
  manufacturerName: string
  releaseYear: number
  unitsSold: number
}

export interface ConsoleRequest {
  name: string
  manufacturerId: number | null
  releaseYear: number | null
  unitsSold: number | null
}

export interface MapManufacturerDto {
  id: number
  name: string
  country: string
  headquartersCity: string
  foundedYear: number
  latitude: number
  longitude: number
  consoleCount: number
}
