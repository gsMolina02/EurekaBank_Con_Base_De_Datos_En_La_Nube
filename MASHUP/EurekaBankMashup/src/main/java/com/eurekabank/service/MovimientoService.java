package com.eurekabank.service;

import com.eurekabank.model.Movimiento;
import com.eurekabank.repository.MovimientoRepository;
import java.util.List;

public class MovimientoService {

    private final MovimientoRepository movimientoRepository = new MovimientoRepository();

    public List<Movimiento> listarPorCuenta(Long idCuenta) {
        return movimientoRepository.listarPorCuenta(idCuenta);
    }

    public List<Movimiento> listarPorCliente(Long idCliente) {
        return movimientoRepository.listarPorCliente(idCliente);
    }
}
