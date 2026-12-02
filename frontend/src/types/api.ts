// Mirrors the API's response DTOs (backend/src/RetroConsoles.Api/Contracts).

export interface ManufacturerDto {
  id: number
  name: string
  country: string
  headquartersCity: string
  foundedYear: number
  latitude: number
  longitude: number
}
